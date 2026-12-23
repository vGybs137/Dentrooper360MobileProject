import { useAuthStore } from "../state/authStore";
import { clearRefreshTokenSecurely } from "../vault/clearRefreshTokenSecurely";

export async function clearAllSecurityState(): Promise<void> {
  await clearRefreshTokenSecurely();
  useAuthStore.getState().clearAll();
}
