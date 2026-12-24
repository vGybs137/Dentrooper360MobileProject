import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import { clearRefreshTokenSecurely } from "../vault/clearRefreshTokenSecurely";

export async function clearAllSecurityState(): Promise<void> {
  await clearRefreshTokenSecurely();
  useProviderSessionStore.getState().clearSession();
  useAuthStore.getState().clearAll();
}
