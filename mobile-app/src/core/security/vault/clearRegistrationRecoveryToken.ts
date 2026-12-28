import { canonicalCustomerId } from "@/shared";

import { REGISTRATION_RECOVERY_PREFIX } from "./credentialVault.constants";
import { setItem } from "./setItem";

export async function clearRegistrationRecoveryToken(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }
  await setItem(`${REGISTRATION_RECOVERY_PREFIX}${id}`, null);
}
