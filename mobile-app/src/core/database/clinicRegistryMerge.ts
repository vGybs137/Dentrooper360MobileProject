export type ClinicRegistryEntry = {
  customerId: string;
  /** Present on operator-scoped clinical stores. Missing on legacy clinic-wide rows. */
  operatorId?: string | null;
  dbName: string;
  isWarm: boolean;
  lastOpenedAt: string | null;
  lastSuccessfulSyncAt: string | null;
  syncScope: string | null;
  scopeVersion: number | null;
  /** Last signed-in provider display name for this clinic on this device. */
  lastUserFullName: string | null;
  /** Last signed-in provider email for this clinic on this device. */
  lastUserEmail: string | null;
  /**
   * True after removal starts and until the local file is gone.
   * Missing means false so older registries stay version 1.
   */
  pendingRemoval?: boolean;
};

/** A pending wipe on either copy of a clinic row survives a registry merge. */
export function mergeClinicRegistryEntry(
  current: ClinicRegistryEntry,
  incoming: ClinicRegistryEntry,
): ClinicRegistryEntry {
  const currentSynced = Date.parse(current.lastSuccessfulSyncAt ?? "");
  const incomingSynced = Date.parse(incoming.lastSuccessfulSyncAt ?? "");
  const incomingIsNewer =
    Number.isFinite(incomingSynced) &&
    (!Number.isFinite(currentSynced) || incomingSynced > currentSynced);

  return {
    ...current,
    customerId: incoming.customerId,
    operatorId: incoming.operatorId ?? current.operatorId ?? null,
    isWarm: current.isWarm || incoming.isWarm,
    lastOpenedAt: incoming.lastOpenedAt ?? current.lastOpenedAt,
    lastSuccessfulSyncAt: incomingIsNewer
      ? incoming.lastSuccessfulSyncAt
      : current.lastSuccessfulSyncAt,
    syncScope: incoming.syncScope ?? current.syncScope,
    scopeVersion: incoming.scopeVersion ?? current.scopeVersion,
    dbName: current.dbName || incoming.dbName,
    lastUserFullName:
      incoming.lastUserFullName ?? current.lastUserFullName ?? null,
    lastUserEmail: incoming.lastUserEmail ?? current.lastUserEmail ?? null,
    pendingRemoval:
      current.pendingRemoval === true || incoming.pendingRemoval === true,
  };
}
