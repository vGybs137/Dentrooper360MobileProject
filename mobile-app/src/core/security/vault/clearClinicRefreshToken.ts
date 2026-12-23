import { canonicalCustomerId } from "@/shared";

import { CLINIC_REFRESH_PREFIX } from "./refreshTokenVault.constants";
import { setItem } from "./setItem";

export async function clearClinicRefreshToken(
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }
  await setItem(`${CLINIC_REFRESH_PREFIX}${id}`, null);
}
