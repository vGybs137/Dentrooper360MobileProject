import { canonicalCustomerId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { readActiveOperatorScope } from "../readActiveOperatorScope";
import { getOrCreateClinicRegistryEntry } from "./getOrCreateClinicRegistryEntry";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

/**
 * Remembers the signed-in operator profile for a clinic so Settings can show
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

  const scope = readActiveOperatorScope();
  const operatorId = scope?.customerId === id ? scope.operatorId : null;
  await getOrCreateClinicRegistryEntry(id, operatorId);
  const state = await loadClinicRegistry();
  const key = operatorStoreKey(id, operatorId) ?? id;
  const entry = state.clinics[key];
  if (!entry) {
    return;
  }

  state.clinics[key] = {
    ...entry,
    lastUserFullName: fullName ?? entry.lastUserFullName,
    lastUserEmail: email ?? entry.lastUserEmail,
  };
  await saveClinicRegistry(state);
}
