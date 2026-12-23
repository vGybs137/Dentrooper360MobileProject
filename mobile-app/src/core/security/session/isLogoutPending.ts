import { LOGOUT_PENDING_KEY } from "../constants/authStorage.constants";
import { getItem } from "../vault/getItem";

const LOGOUT_PENDING_VALUE = "1";

export async function isLogoutPending(): Promise<boolean> {
  const value = await getItem(LOGOUT_PENDING_KEY);
  return value === LOGOUT_PENDING_VALUE;
}
