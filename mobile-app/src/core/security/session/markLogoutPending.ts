import { LOGOUT_PENDING_KEY } from "../constants/authStorage.constants";
import { setItem } from "../vault/setItem";

const LOGOUT_PENDING_VALUE = "1";

export async function markLogoutPending(): Promise<void> {
  await setItem(LOGOUT_PENDING_KEY, LOGOUT_PENDING_VALUE);
}
