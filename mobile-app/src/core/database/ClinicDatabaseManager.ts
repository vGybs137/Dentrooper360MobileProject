import { Database } from "@nozbe/watermelondb";
import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { canonicalCustomerId } from "@/shared";

import { captureClinicalDatabaseScope } from "./captureClinicalDatabaseScope";
import { waitForClinicSyncIdle } from "./clinicSyncLock";
import { closeClinicDatabase } from "./closeClinicDatabase";
import { deleteClinicOperatorData } from "./deleteClinicOperatorData";
import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import {
  demoteOperatorClinicDatabase,
  type DemoteClinicResult,
} from "./demoteOperatorClinicDatabase";
import { destroyClinicSqliteOperatorKeyAfterFilesGone } from "./destroyClinicSqliteOperatorKeyAfterFilesGone";
import { enforceOperatorWarmBudget } from "./enforceOperatorWarmBudget";
import { inspectOperatorClinicUnsyncedChanges } from "./inspectOperatorClinicUnsyncedChanges";
import { openCapturedOperatorStore } from "./openCapturedOperatorStore";
import { openOperatorClinicForInspection } from "./openOperatorClinicForInspection";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import {
  customerIdFromOperatorStoreKey,
  operatorIdFromOperatorStoreKey,
} from "./operatorStoreKey";
import { queuePendingClinicSqliteDeletes } from "./queuePendingClinicSqliteDeletes";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";
import type { ClinicRegistryEntry } from "./registry/clinicRegistry.types";
import { getOrCreateClinicRegistryEntry } from "./registry/getOrCreateClinicRegistryEntry";
import { lookupClinicRegistryEntry } from "./registry/lookupClinicRegistryEntry";
import { markClinicOpened } from "./registry/markClinicOpened";
import { resetAllClinicOperatorData } from "./resetAllClinicOperatorData";
import { sameOperatorScope } from "./sameOperatorScope";

export type { DemoteClinicResult };

function inFlightOpenKey(scope: ActiveOperatorScope): string {
  return `${scope.storeKey}|${scope.sessionEpoch}|${scope.generation}`;
}

/**
 * Owns per customer/operator WatermelonDB instances.
 * setActive waits for in-flight sync, then enforces the warm-clinic LRU budget.
 */
class ClinicDatabaseManager {
  private activeStoreKey: string | null = null;
  private activeScope: ActiveOperatorScope | null = null;
  private readonly openDatabases = new Map<string, OpenClinicHandle>();
  private readonly inFlightOpens = new Map<string, Promise<Database>>();
  private enforceBudgetChain: Promise<void> = Promise.resolve();
  /** When true, refuse new opens so wipe/remove can close + unlink files. */
  private exclusiveWipe = false;
  private readonly listeners = new Set<() => void>();
  /**
   * Pushes the clinic outbox before demotion. Bootstrap binds core/sync here.
   * When unbound, a clinic with unsynced rows stays warm.
   */
  drainBeforeDemote:
    | ((customerId: string, operatorId: string) => Promise<void>)
    | null = null;

  getActiveCustomerId(): string | null {
    return this.liveHandle()
      ? customerIdFromOperatorStoreKey(this.activeStoreKey)
      : null;
  }

  getActiveOperatorId(): string | null {
    return this.liveHandle()
      ? operatorIdFromOperatorStoreKey(this.activeStoreKey)
      : null;
  }

  beginExclusiveWipe(): void {
    this.exclusiveWipe = true;
  }

  endExclusiveWipe(): void {
    this.exclusiveWipe = false;
  }

  isExclusiveWipe(): boolean {
    return this.exclusiveWipe;
  }

  subscribe(listener: () => void): () => void {
    this.listeners.add(listener);
    return () => {
      this.listeners.delete(listener);
    };
  }

  private notify(): void {
    for (const listener of this.listeners) {
      listener();
    }
  }

  /** Immediately withholds the active clinical handle. Closing files may follow. */
  sealActiveAccess(): void {
    this.activeStoreKey = null;
    this.activeScope = null;
    this.notify();
  }

  /** Seals only when the published handle still belongs to the captured session. */
  sealCapturedActiveAccess(captured: ActiveOperatorScope): void {
    if (this.activeScope && sameOperatorScope(this.activeScope, captured)) {
      this.sealActiveAccess();
    }
  }

  private liveHandle(): OpenClinicHandle | null {
    const current = readActiveOperatorScope();
    if (
      !current ||
      !this.activeScope ||
      !this.activeStoreKey ||
      !sameOperatorScope(this.activeScope, current) ||
      this.activeStoreKey !== current.storeKey
    ) {
      return null;
    }

    const handle = this.openDatabases.get(this.activeStoreKey);
    if (!handle || !sameOperatorScope(handle.scope, current)) {
      return null;
    }

    return handle;
  }

  async releaseOpenDatabases(shouldAbort?: () => boolean): Promise<void> {
    if (shouldAbort?.()) {
      return;
    }

    const pending = [...this.inFlightOpens.values()];
    await Promise.allSettled(pending);
    if (shouldAbort?.()) {
      return;
    }

    const current = readActiveOperatorScope();
    if (!current) {
      this.sealActiveAccess();
    } else if (
      this.activeScope &&
      !sameOperatorScope(this.activeScope, current)
    ) {
      this.sealCapturedActiveAccess(this.activeScope);
    }

    const ids = [...this.openDatabases.keys()];
    for (const id of ids) {
      if (shouldAbort?.()) {
        this.notify();
        return;
      }
      const handle = this.openDatabases.get(id);
      if (handle && current && sameOperatorScope(handle.scope, current)) {
        continue;
      }
      await this.closeOpenHandle(id, handle?.scope.generation);
    }
    this.notify();
  }

  requireActive(): Database {
    const handle = this.liveHandle();
    if (!handle) {
      throw new Error(
        "Clinic database is not ready. Call clinicDatabaseManager.ensureActive(customerId) first.",
      );
    }

    return handle.database;
  }

  tryGetActive(): Database | null {
    return this.liveHandle()?.database ?? null;
  }

  async ensureActive(customerId: string): Promise<Database> {
    const scope = captureClinicalDatabaseScope(customerId);
    const live = this.liveHandle();
    if (live && sameOperatorScope(live.scope, scope)) {
      return live.database;
    }

    return this.setActive(customerId);
  }

  async setActive(customerId: string): Promise<Database> {
    const captured = captureClinicalDatabaseScope(customerId);
    const previous = this.activeStoreKey;
    if (previous && previous !== captured.storeKey) {
      await waitForClinicSyncIdle(
        customerIdFromOperatorStoreKey(previous) ?? customerId,
      );
      if (!sameOperatorScope(captured, readActiveOperatorScope())) {
        throw new Error(
          "Clinic database activation was discarded after the operator session changed.",
        );
      }
    }
    await waitForClinicSyncIdle(customerId);
    if (!sameOperatorScope(captured, readActiveOperatorScope())) {
      throw new Error(
        "Clinic database activation was discarded after the operator session changed.",
      );
    }

    const database = await this.getOrOpen(customerId);
    if (!sameOperatorScope(captured, readActiveOperatorScope())) {
      throw new Error(
        "Clinic database activation was discarded after the operator session changed.",
      );
    }
    this.activeStoreKey = captured.storeKey;
    this.activeScope = captured;
    this.notify();
    await markClinicOpened(captured.customerId, captured.operatorId);
    if (!sameOperatorScope(captured, readActiveOperatorScope())) {
      this.sealCapturedActiveAccess(captured);
      throw new Error(
        "Clinic database activation was discarded after the operator session changed.",
      );
    }
    await this.enforceWarmBudget(captured.storeKey);
    if (!sameOperatorScope(captured, readActiveOperatorScope())) {
      this.sealCapturedActiveAccess(captured);
      throw new Error(
        "Clinic database activation was discarded after the operator session changed.",
      );
    }
    return database;
  }

  async getOrOpen(customerId: string): Promise<Database> {
    if (this.exclusiveWipe) {
      throw new Error(
        "Clinic database opens are suspended while local data is being cleared.",
      );
    }

    const captured = captureClinicalDatabaseScope(customerId);
    const existing = this.openDatabases.get(captured.storeKey);
    if (existing && sameOperatorScope(existing.scope, captured)) {
      return existing.database;
    }
    if (existing) {
      await this.closeOpenHandle(captured.storeKey, existing.scope.generation);
    }

    const flightKey = inFlightOpenKey(captured);
    const inFlight = this.inFlightOpens.get(flightKey);
    if (inFlight) {
      return inFlight;
    }

    const openPromise = openCapturedOperatorStore(
      {
        isExclusiveWipe: () => this.exclusiveWipe,
        openDatabases: this.openDatabases,
        notify: () => this.notify(),
      },
      captured,
    ).finally(() => {
      if (this.inFlightOpens.get(flightKey) === openPromise) {
        this.inFlightOpens.delete(flightKey);
      }
    });

    this.inFlightOpens.set(flightKey, openPromise);
    return openPromise;
  }

  async hasUnsyncedChanges(customerId?: string): Promise<boolean> {
    const scope = readActiveOperatorScope();
    const id = canonicalCustomerId(customerId) ?? scope?.customerId ?? null;
    if (!id || !scope || scope.customerId !== id) {
      return false;
    }

    const database = await this.getOrOpen(id);
    if (!sameOperatorScope(scope, readActiveOperatorScope())) {
      return false;
    }
    return watermelonHasUnsyncedChanges({ database });
  }

  async wasColdBeforeOpen(customerId: string): Promise<boolean> {
    const scope = captureClinicalDatabaseScope(customerId);
    const entry = await lookupClinicRegistryEntry(
      scope.customerId,
      scope.operatorId,
    );
    if (!entry?.operatorId || entry.operatorId !== scope.operatorId) {
      return false;
    }
    return !entry.isWarm;
  }

  async demoteClinic(
    customerId: string,
    operatorId: string,
  ): Promise<DemoteClinicResult> {
    return demoteOperatorClinicDatabase(
      {
        activeStoreKey: this.activeStoreKey,
        openDatabases: this.openDatabases,
        drainBeforeDemote: this.drainBeforeDemote,
        closeOpenHandle: (storeKey, generation) =>
          this.closeOpenHandle(storeKey, generation),
        readActiveStoreKey: () => this.activeStoreKey,
      },
      customerId,
      operatorId,
    );
  }

  async enforceWarmBudget(activeStoreKey?: string | null): Promise<void> {
    const run = this.enforceBudgetChain.then(() =>
      enforceOperatorWarmBudget(
        {
          demoteClinic: (customerId, operatorId) =>
            this.demoteClinic(customerId, operatorId),
        },
        activeStoreKey ?? this.activeStoreKey,
      ),
    );
    this.enforceBudgetChain = run.then(
      () => undefined,
      () => undefined,
    );
    await run;
  }

  private databaseMap(): Map<string, Database> {
    const databases = new Map<string, Database>();
    for (const [key, handle] of this.openDatabases) {
      databases.set(key, handle.database);
    }
    return databases;
  }

  private async closeOpenHandle(
    storeKey: string,
    expectedGeneration?: number,
  ): Promise<void> {
    const handle = this.openDatabases.get(storeKey);
    if (!handle) {
      return;
    }
    if (
      expectedGeneration != null &&
      handle.scope.generation !== expectedGeneration
    ) {
      return;
    }

    this.openDatabases.delete(storeKey);
    if (
      this.activeStoreKey === storeKey &&
      this.activeScope &&
      sameOperatorScope(this.activeScope, handle.scope)
    ) {
      this.activeStoreKey = null;
      this.activeScope = null;
    }
    this.notify();
    try {
      await closeClinicDatabase(handle.database);
    } catch (error) {
      console.warn(
        `[ClinicDatabase] unsafeClose failed for ${storeKey}`,
        error,
      );
    }
  }

  private async unlinkClinicFiles(dbName: string): Promise<boolean> {
    const deleted = await deleteClinicSqliteFiles(dbName);
    if (!deleted) {
      await queuePendingClinicSqliteDeletes([dbName]);
    }
    return deleted;
  }

  async deleteClinicData(customerId: string): Promise<void> {
    await deleteClinicOperatorData(
      {
        openScopes: this.openDatabases,
        activeStoreKey: this.activeStoreKey,
        closeOpenHandle: (storeKey, generation) =>
          this.closeOpenHandle(storeKey, generation),
        unlinkClinicFiles: (dbName) => this.unlinkClinicFiles(dbName),
        inspectUnsyncedChanges: (storeKey) =>
          inspectOperatorClinicUnsyncedChanges(
            this.openDatabases.get(storeKey),
            () =>
              openOperatorClinicForInspection(storeKey, (customerId) =>
                this.getOrOpen(customerId),
              ),
          ),
        destroyOperatorKey: (customerId, operatorId, dbName) =>
          destroyClinicSqliteOperatorKeyAfterFilesGone(
            customerId,
            operatorId,
            dbName,
          ),
        clearActiveIfCustomer: (customerId) => {
          const current = readActiveOperatorScope();
          if (current && current.customerId === customerId) {
            this.sealCapturedActiveAccess(current);
          }
        },
        notify: () => this.notify(),
      },
      customerId,
    );
  }

  async resetAll(): Promise<void> {
    await resetAllClinicOperatorData({
      openDatabases: this.databaseMap(),
      activeStoreKey: this.activeStoreKey,
      closeOpenHandle: (storeKey) => this.closeOpenHandle(storeKey),
      unlinkClinicFiles: async (dbName) => {
        await this.unlinkClinicFiles(dbName);
      },
      clearAllHandles: () => {
        this.openDatabases.clear();
        this.sealActiveAccess();
      },
    });
  }

  async getRegistryEntry(customerId: string): Promise<ClinicRegistryEntry> {
    const scope = captureClinicalDatabaseScope(customerId);
    return getOrCreateClinicRegistryEntry(scope.customerId, scope.operatorId);
  }
}

export const clinicDatabaseManager = new ClinicDatabaseManager();
