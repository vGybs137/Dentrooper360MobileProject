import { LOGOUT_PENDING_KEY } from "../constants/authStorage.constants";
import { setItem } from "../vault/setItem";

export async function clearLogoutPending(): Promise<void> {
  await setItem(LOGOUT_PENDING_KEY, null);
}
