import { LOGOUT_PENDING_KEY } from "@/constants/storage";
import { getItem, setItem } from "@/core/security/vault/secureStorage";

const LOGOUT_PENDING_VALUE = "1";

export async function markLogoutPending(): Promise<void> {
  await setItem(LOGOUT_PENDING_KEY, LOGOUT_PENDING_VALUE);
}

export async function clearLogoutPending(): Promise<void> {
  await setItem(LOGOUT_PENDING_KEY, null);
}

export async function isLogoutPending(): Promise<boolean> {
  const value = await getItem(LOGOUT_PENDING_KEY);
  return value === LOGOUT_PENDING_VALUE;
}
