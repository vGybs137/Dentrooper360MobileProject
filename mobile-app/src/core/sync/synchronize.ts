import {
  synchronize as watermelonSynchronize,
  type SyncDatabaseChangeSet,
} from "@nozbe/watermelondb/sync";

import { ApiError } from "@/core/api";
import {
  clearClinicSyncInFlight,
  clinicDatabaseManager,
  getClinicSyncInFlight,
  markClinicSynced,
  readActiveOperatorScope,
  setClinicSyncInFlight,
  type ActiveOperatorScope,
} from "@/core/database";
import {
  canonicalCustomerId,
  isSyncScopeProviderPanelEnabled,
} from "@/shared";

import { pullChanges } from "./api/pullChanges";
import { pushChanges } from "./api/pushChanges";
import { assertCapturedOperatorScope } from "./assertCapturedOperatorScope";
import {
  assertClinicSyncBinding,
  type SynchronizeOptions,
} from "./assertClinicSyncBinding";
import { backfillPhotosWithoutFailingSync } from "./backfillPhotosWithoutFailingSync";
import { canSyncOnCurrentNetwork } from "./canSyncOnCurrentNetwork";
import {
  MIGRATIONS_ENABLED_AT_VERSION,
  SYNC_WIFI_ONLY_MESSAGE,
} from "./constants/sync.constants";
import { pullClinicalChanges } from "./pullClinicalChanges";
import { syncPatientPhotos } from "./patientPhotoSync";
import {
  hydrateSyncStatusStore,
  markSyncSucceeded,
  useSyncStatusStore,
} from "./state/syncStatusStore";
import { toPullMigration } from "./toPullMigration";
import { isTransientSyncError } from "./syncRetry";
import type { MobilePushRequest } from "./types";

export type { SynchronizeOptions };

const inFlightScopes = new Map<string, ActiveOperatorScope>();

async function assertSyncNetworkAllowed(): Promise<void> {
  await hydrateSyncStatusStore();
  const wifiOnly = useSyncStatusStore.getState().syncWifiOnly;
  const { allowed, reason } = await canSyncOnCurrentNetwork(wifiOnly);

  if (allowed) {
    return;
  }

  if (reason === "cellular") {
    throw new ApiError(SYNC_WIFI_ONLY_MESSAGE, 422);
  }

  throw new ApiError("Unable to reach the server.", 0);
}

function isMobilePushConflict(error: unknown): boolean {
  return error instanceof ApiError && error.status === 409;
}

/**
 * One pull+push cycle for a single clinic DB.
 * Never calls unsafeResetDatabase — conflicts must retry sync, not wipe.
 */
async function runSynchronizeOnce(
  customerId: string,
  options: SynchronizeOptions,
  captured: ActiveOperatorScope,
): Promise<void> {
  await assertClinicSyncBinding(customerId, options);
  if (captured.customerId !== customerId) {
    throw new ApiError("A signed-in operator is required before sync.", 401);
  }
  assertCapturedOperatorScope(captured);
  const database = await clinicDatabaseManager.getOrOpen(customerId);
  assertCapturedOperatorScope(captured);

  let appliedSyncScope: string | null = null;
  let scopeVersion: number | null = null;

  await watermelonSynchronize({
    database,
    pullChanges: async ({ lastPulledAt, schemaVersion, migration }) => {
      await assertClinicSyncBinding(customerId, options);
      assertCapturedOperatorScope(captured);
      const response = await pullClinicalChanges(
        {
          customerId,
          lastPulledAt: lastPulledAt ?? 0,
          schemaVersion,
          migration: toPullMigration(migration),
        },
        pullChanges,
      );

      assertCapturedOperatorScope(captured);
      appliedSyncScope = response.appliedSyncScope ?? null;
      scopeVersion =
        typeof response.scopeVersion === "number" ? response.scopeVersion : null;

      return {
        changes: response.changes as SyncDatabaseChangeSet,
        timestamp: response.timestamp,
      };
    },
    pushChanges: async ({ changes, lastPulledAt }) => {
      await assertClinicSyncBinding(customerId, options);
      assertCapturedOperatorScope(captured);
      await pushChanges({
        customerId,
        lastPulledAt,
        changes: changes as MobilePushRequest["changes"],
      });
      assertCapturedOperatorScope(captured);
    },
    migrationsEnabledAtVersion: MIGRATIONS_ENABLED_AT_VERSION,
  });

  assertCapturedOperatorScope(captured);
  const syncedAt = Date.now();
  const persistPanel = isSyncScopeProviderPanelEnabled();
  assertCapturedOperatorScope(captured);
  await markClinicSynced(
    customerId,
    new Date(syncedAt),
    persistPanel ? appliedSyncScope : "full_clinic",
    persistPanel ? scopeVersion : 1,
    captured.operatorId,
  );
  assertCapturedOperatorScope(captured);
  await hydrateSyncStatusStore();
  assertCapturedOperatorScope(captured);
  if (
    clinicDatabaseManager.getActiveCustomerId() === customerId &&
    clinicDatabaseManager.getActiveOperatorId() === captured.operatorId
  ) {
    markSyncSucceeded(syncedAt);
  }

  assertCapturedOperatorScope(captured);
  await backfillPhotosWithoutFailingSync(async () => {
    assertCapturedOperatorScope(captured);
    await syncPatientPhotos(database, customerId);
    assertCapturedOperatorScope(captured);
  });
}

async function runSynchronizeWithRetries(
  customerId: string,
  options: SynchronizeOptions,
  captured: ActiveOperatorScope,
): Promise<void> {
  try {
    await runSynchronizeOnce(customerId, options, captured);
  } catch (error) {
    if (isMobilePushConflict(error) || isTransientSyncError(error)) {
      // 409: another writer won. Transient network errors get one retry.
      // Do not switch clinics and never reset the local DB.
      assertCapturedOperatorScope(captured);
      await runSynchronizeOnce(customerId, options, captured);
      return;
    }

    throw error;
  }
}

export async function synchronize(
  customerId: string,
  options: SynchronizeOptions = {},
): Promise<void> {
  const normalized = canonicalCustomerId(customerId);
  if (!normalized) {
    throw new ApiError("customerId is required for sync.", 400);
  }

  await assertClinicSyncBinding(normalized, options);
  const captured = readActiveOperatorScope();
  if (!captured || captured.customerId !== normalized) {
    throw new ApiError("A signed-in operator is required before sync.", 401);
  }

  if (options.allowBackgroundClinic) {
    await clinicDatabaseManager.getOrOpen(normalized);
  } else {
    // Foreground: open and set active before network gate (offline enter still works
    // when callers only need ensureActive — sync itself requires network after this).
    await clinicDatabaseManager.ensureActive(normalized);
  }
  assertCapturedOperatorScope(captured);

  await assertSyncNetworkAllowed();
  assertCapturedOperatorScope(captured);

  const existing = getClinicSyncInFlight(normalized);
  if (existing) {
    const existingScope = inFlightScopes.get(normalized);
    if (
      existingScope &&
      existingScope.generation === captured.generation &&
      existingScope.sessionEpoch === captured.sessionEpoch &&
      existingScope.operatorId === captured.operatorId
    ) {
      return existing;
    }
    await existing.catch(() => undefined);
    assertCapturedOperatorScope(captured);
  }

  const inFlight = (async () => {
    assertCapturedOperatorScope(captured);
    await runSynchronizeWithRetries(normalized, options, captured);
  })().finally(() => {
    clearClinicSyncInFlight(normalized, inFlight);
    if (inFlightScopes.get(normalized) === captured) {
      inFlightScopes.delete(normalized);
    }
  });
  inFlightScopes.set(normalized, captured);

  setClinicSyncInFlight(normalized, inFlight);
  return inFlight;
}
