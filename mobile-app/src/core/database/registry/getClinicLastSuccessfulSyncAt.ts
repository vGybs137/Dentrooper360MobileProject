import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";

/** Milliseconds since epoch, or null if this clinic has never synced successfully. */
export async function getClinicLastSuccessfulSyncAt(
  customerId: string,
): Promise<number | null> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }

  const state = await loadClinicRegistry();
  const raw = state.clinics[id]?.lastSuccessfulSyncAt;
  if (!raw) {
    return null;
  }

  const parsed = Date.parse(raw);
  return Number.isFinite(parsed) ? parsed : null;
}
