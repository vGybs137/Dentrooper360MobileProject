import { canonicalCustomerId } from "@/shared";

import { getOrCreateClinicRegistryEntry } from "./getOrCreateClinicRegistryEntry";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

/**
 * Remembers the signed-in provider profile for a clinic so Settings can show
 * user identity instead of a raw customer id.
 */
export async function rememberClinicUserProfile(
  customerId: string,
  profile: { fullName?: string | null; email?: string | null },
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const fullName = profile.fullName?.trim() || null;
  const email = profile.email?.trim() || null;
  if (!fullName && !email) {
    return;
  }

  await getOrCreateClinicRegistryEntry(id);
  const state = await loadClinicRegistry();
  const entry = state.clinics[id];
  if (!entry) {
    return;
  }

  state.clinics[id] = {
    ...entry,
    lastUserFullName: fullName ?? entry.lastUserFullName,
    lastUserEmail: email ?? entry.lastUserEmail,
  };
  await saveClinicRegistry(state);
}
