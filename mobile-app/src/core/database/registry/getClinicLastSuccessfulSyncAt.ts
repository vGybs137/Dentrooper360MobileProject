import { lookupClinicRegistryEntry } from "./lookupClinicRegistryEntry";

/** Milliseconds since epoch, or null if this operator store has never synced successfully. */
export async function getClinicLastSuccessfulSyncAt(
  customerId: string,
): Promise<number | null> {
  const entry = await lookupClinicRegistryEntry(customerId);
  const raw = entry?.operatorId ? entry.lastSuccessfulSyncAt : null;
  if (!raw) {
    return null;
  }

  const parsed = Date.parse(raw);
  return Number.isFinite(parsed) ? parsed : null;
}
