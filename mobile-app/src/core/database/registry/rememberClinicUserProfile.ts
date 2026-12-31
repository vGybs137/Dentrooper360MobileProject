import { canonicalCustomerId } from "@/shared";

import { operatorStoreKey } from "../operatorStoreKey";
import { readSavedOperatorIdentity } from "../readSavedOperatorIdentity";
import { getOrCreateClinicRegistryEntry } from "./getOrCreateClinicRegistryEntry";
import { mutateClinicRegistry } from "./mutateClinicRegistry";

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

  const identity = readSavedOperatorIdentity();
  const operatorId = identity?.customerId === id ? identity.operatorId : null;
  if (!operatorId) {
    return;
  }

  await getOrCreateClinicRegistryEntry(id, operatorId);
  const storeKey = operatorStoreKey(id, operatorId);
  if (!storeKey) {
    return;
  }

  await mutateClinicRegistry((state) => {
    const entry = state.clinics[storeKey];
    if (!entry || entry.operatorId !== operatorId) {
      return;
    }

    state.clinics[storeKey] = {
      ...entry,
      lastUserFullName: fullName ?? entry.lastUserFullName,
      lastUserEmail: email ?? entry.lastUserEmail,
    };
  });
}
