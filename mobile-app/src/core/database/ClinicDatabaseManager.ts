import { Database } from "@nozbe/watermelondb";
import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { useAuthStore } from "@/core/security";
import { canonicalCustomerId, isWarmLruDemoteEnabled } from "@/shared";

import { closeClinicDatabase } from "./closeClinicDatabase";
import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { deleteClinicOperatorData } from "./deleteClinicOperatorData";
import {
  demoteOperatorClinicDatabase,
  type DemoteClinicResult,
} from "./demoteOperatorClinicDatabase";
import { getFreeDiskBytes } from "./getFreeDiskBytes";
import { isLegacyClinicDbName } from "./isLegacyClinicDbName";
import { resetAllClinicOperatorData } from "./resetAllClinicOperatorData";
import {
  customerIdFromOperatorStoreKey,
  operatorIdFromOperatorStoreKey,
  operatorStoreKey,
} from "./operatorStoreKey";
import { readActiveOperatorScope } from "./readActiveOperatorScope";
import type { ClinicRegistryEntry } from "./registry/clinicRegistry.types";
import { getOrCreateClinicRegistryEntry } from "./registry/getOrCreateClinicRegistryEntry";
import { listWarmClinicsByLru } from "./registry/listWarmClinicsByLru";
import { lookupClinicRegistryEntry } from "./registry/lookupClinicRegistryEntry";
import { markClinicOpened } from "./registry/markClinicOpened";
import { waitForClinicSyncIdle } from "./clinicSyncLock";
import { openClinicDatabase } from "./openClinicDatabase";
import { queuePendingClinicSqliteDeletes } from "./queuePendingClinicSqliteDeletes";
import { recordWarmCount } from "./warmClinicMetrics";
import { resolveWarmClinicPolicy } from "./warmClinicPolicy";

export type { DemoteClinicResult };

/**
 * Owns per customer/operator WatermelonDB instances.
 * setActive waits for in-flight sync, then enforces the warm-clinic LRU budget.
 */
class ClinicDatabaseManager {
  private activeStoreKey: string | null = null;
  private readonly openDatabases = new Map<string, Database>();
  private readonly inFlightOpens = new Map<string, Promise<Database>>();
  private enforceBudgetChain: Promise<void> = Promise.resolve();
  /** When true, refuse new opens so wipe/remove can close + unlink files. */
  private exclusiveWipe = false;
  private readonly listeners = new Set<() => void>();
  /**
   * Pushes the clinic outbox before demotion. Bootstrap binds core/sync here.
   * When unbound, a clinic with unsynced rows stays warm.
   */
  drainBeforeDemote: ((customerId: string) => Promise<void>) | null = null;

  getActiveCustomerId(): string | null {
    return customerIdFromOperatorStoreKey(this.activeStoreKey);
  }

  getActiveOperatorId(): string | null {
    return operatorIdFromOperatorStoreKey(this.activeStoreKey);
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

  async releaseOpenDatabases(shouldAbort?: () => boolean): Promise<void> {
    if (shouldAbort?.()) {
      return;
    }

    const pending = [...this.inFlightOpens.values()];
    await Promise.allSettled(pending);
    if (shouldAbort?.()) {
      return;
    }

    this.activeStoreKey = null;
    const ids = [...this.openDatabases.keys()];
    for (const id of ids) {
      if (shouldAbort?.()) {
        this.notify();
        return;
      }
      await this.closeOpenHandle(id);
    }
    this.notify();
  }

  private adoptStoreKey(customerId: string): string {
    const scope = readActiveOperatorScope();
    const id = canonicalCustomerId(customerId);
    if (!id) {
      throw new Error("customerId is required to open a clinic database.");
    }
    if (!scope || scope.customerId !== id) {
      throw new Error(
        "A signed-in operator is required to open a clinical database.",
      );
    }

    return scope.storeKey;
  }

  requireActive(): Database {
    if (!this.activeStoreKey) {
      throw new Error(
        "Clinic database is not ready. Call clinicDatabaseManager.ensureActive(customerId) first.",
      );
    }

    const database = this.openDatabases.get(this.activeStoreKey);
    if (!database) {
      throw new Error(
        `Clinic database for ${this.activeStoreKey} is not open. Call ensureActive first.`,
      );
    }

    return database;
  }

  tryGetActive(): Database | null {
    if (!this.activeStoreKey) {
      return null;
    }

    return this.openDatabases.get(this.activeStoreKey) ?? null;
  }

  async ensureActive(customerId: string): Promise<Database> {
    const storeKey = this.adoptStoreKey(customerId);

    if (this.activeStoreKey === storeKey && this.openDatabases.has(storeKey)) {
      return this.openDatabases.get(storeKey)!;
    }

    return this.setActive(customerId);
  }

  async setActive(customerId: string): Promise<Database> {
    const storeKey = this.adoptStoreKey(customerId);
    const previous = this.activeStoreKey;
    if (previous && previous !== storeKey) {
      await waitForClinicSyncIdle(
        customerIdFromOperatorStoreKey(previous) ?? customerId,
      );
    }
    await waitForClinicSyncIdle(customerId);

    const database = await this.getOrOpen(customerId);
    const currentStoreKey = this.adoptStoreKey(customerId);
    this.activeStoreKey = currentStoreKey;
    this.notify();
    await markClinicOpened(customerId);
    await this.enforceWarmBudget(currentStoreKey);
    return database;
  }

  async getOrOpen(customerId: string): Promise<Database> {
    if (this.exclusiveWipe) {
      throw new Error(
        "Clinic database opens are suspended while local data is being cleared.",
      );
    }

    const storeKey = this.adoptStoreKey(customerId);
    const existing = this.openDatabases.get(storeKey);
    if (existing) {
      return existing;
    }

    if (useAuthStore.getState().logoutInProgress) {
      throw new Error(
        "Clinic database opens are suspended while signing out.",
      );
    }

    const inFlight = this.inFlightOpens.get(storeKey);
    if (inFlight) {
      return inFlight;
    }

    const openPromise = (async () => {
      if (useAuthStore.getState().logoutInProgress || this.exclusiveWipe) {
        throw new Error(
          "Clinic database opens are suspended while signing out.",
        );
      }
      const scope = readActiveOperatorScope();
      const entry = await getOrCreateClinicRegistryEntry(
        customerId,
        scope?.operatorId,
      );
      if (
        !entry.operatorId ||
        entry.operatorId !== scope?.operatorId ||
        isLegacyClinicDbName(entry.dbName) ||
        !entry.dbName
      ) {
        throw new Error(
          "Refusing to open a clinical database that is not bound to the signed-in operator.",
        );
      }
      const database = await openClinicDatabase(entry.dbName);
      if (useAuthStore.getState().logoutInProgress || this.exclusiveWipe) {
        try {
          await closeClinicDatabase(database);
        } catch {
          // The handle must not stay open after sign-out.
        }
        throw new Error(
          "Clinic database opens are suspended while signing out.",
        );
      }
      const stillCurrent = readActiveOperatorScope();
      if (!stillCurrent || stillCurrent.storeKey !== storeKey) {
        try {
          await closeClinicDatabase(database);
        } catch {
          // A stale open must not attach to the newly active operator.
        }
        throw new Error(
          "Clinic database open was discarded after the operator session changed.",
        );
      }
      this.openDatabases.set(storeKey, database);
      this.notify();
      return database;
    })().finally(() => {
      if (this.inFlightOpens.get(storeKey) === openPromise) {
        this.inFlightOpens.delete(storeKey);
      }
    });

    this.inFlightOpens.set(storeKey, openPromise);
    return openPromise;
  }

  async hasUnsyncedChanges(customerId?: string): Promise<boolean> {
    const scope = readActiveOperatorScope();
    const id = canonicalCustomerId(customerId) ?? scope?.customerId ?? null;
    if (!id || !scope || scope.customerId !== id) {
      return false;
    }

    const database = await this.getOrOpen(id);
    return watermelonHasUnsyncedChanges({ database });
  }

  async wasColdBeforeOpen(customerId: string): Promise<boolean> {
    const entry = await lookupClinicRegistryEntry(customerId);
    if (!entry?.operatorId) {
      return false;
    }
    return !entry.isWarm;
  }

  async demoteClinic(
    customerId: string,
    operatorId?: string | null,
  ): Promise<DemoteClinicResult> {
    return demoteOperatorClinicDatabase(
      {
        activeStoreKey: this.activeStoreKey,
        openDatabases: this.openDatabases,
        drainBeforeDemote: this.drainBeforeDemote,
        closeOpenHandle: (storeKey) => this.closeOpenHandle(storeKey),
      },
      customerId,
      operatorId,
    );
  }

  async enforceWarmBudget(activeStoreKey?: string | null): Promise<void> {
    const run = this.enforceBudgetChain.then(() =>
      this.runEnforceWarmBudget(activeStoreKey ?? this.activeStoreKey),
    );
    this.enforceBudgetChain = run.then(
      () => undefined,
      () => undefined,
    );
    await run;
  }

  private async runEnforceWarmBudget(
    activeStoreKey: string | null,
  ): Promise<void> {
    if (!isWarmLruDemoteEnabled()) {
      const warm = await listWarmClinicsByLru();
      recordWarmCount(warm.length);
      return;
    }

    const policy = resolveWarmClinicPolicy();
    const maxAttempts = 8;

    for (let attempt = 0; attempt < maxAttempts; attempt += 1) {
      const warm = await listWarmClinicsByLru();
      recordWarmCount(warm.length);

      const freeDisk = await getFreeDiskBytes();
      const overCount = warm.length > policy.maxWarmClinics;
      const lowDisk =
        freeDisk != null && freeDisk < policy.minFreeDiskBytes && warm.length > 1;

      if (!overCount && !lowDisk) {
        return;
      }

      const victim = warm.find((entry) => {
        const key = operatorStoreKey(entry.customerId, entry.operatorId);
        return key !== activeStoreKey;
      });
      if (!victim) {
        return;
      }

      const result = await this.demoteClinic(
        victim.customerId,
        victim.operatorId,
      );
      if (result !== "demoted") {
        return;
      }
    }
  }

  private async closeOpenHandle(storeKey: string): Promise<void> {
    const database = this.openDatabases.get(storeKey);
    if (!database) {
      return;
    }

    this.openDatabases.delete(storeKey);
    this.notify();
    try {
      await closeClinicDatabase(database);
    } catch (error) {
      console.warn(
        `[ClinicDatabase] unsafeClose failed for ${storeKey}`,
        error,
      );
    }
  }

  private async unlinkClinicFiles(dbName: string): Promise<void> {
    const deleted = await deleteClinicSqliteFiles(dbName);
    if (!deleted) {
      await queuePendingClinicSqliteDeletes([dbName]);
    }
  }

  async deleteClinicData(customerId: string): Promise<void> {
    await deleteClinicOperatorData(
      {
        openDatabases: this.openDatabases,
        activeStoreKey: this.activeStoreKey,
        closeOpenHandle: (storeKey) => this.closeOpenHandle(storeKey),
        unlinkClinicFiles: (dbName) => this.unlinkClinicFiles(dbName),
        clearActiveIfCustomer: () => {
          this.activeStoreKey = null;
        },
        notify: () => this.notify(),
      },
      customerId,
    );
  }

  async resetAll(): Promise<void> {
    await resetAllClinicOperatorData({
      openDatabases: this.openDatabases,
      activeStoreKey: this.activeStoreKey,
      closeOpenHandle: (storeKey) => this.closeOpenHandle(storeKey),
      unlinkClinicFiles: (dbName) => this.unlinkClinicFiles(dbName),
      clearAllHandles: () => {
        this.openDatabases.clear();
        this.activeStoreKey = null;
        this.notify();
      },
    });
  }

  async getRegistryEntry(customerId: string): Promise<ClinicRegistryEntry> {
    return getOrCreateClinicRegistryEntry(
      customerId,
      readActiveOperatorScope()?.operatorId,
    );
  }
}

export const clinicDatabaseManager = new ClinicDatabaseManager();
