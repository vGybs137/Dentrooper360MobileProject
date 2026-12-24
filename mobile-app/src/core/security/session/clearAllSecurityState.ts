import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import { clearRefreshTokenSecurely } from "../vault/clearRefreshTokenSecurely";

export async function clearAllSecurityState(): Promise<void> {
  const auth = useAuthStore.getState();
  auth.beginLogout();
  try {
    await clearRefreshTokenSecurely();
    useProviderSessionStore.getState().clearSession();
    useAuthStore.getState().clearAll();
  } finally {
    useAuthStore.getState().endLogout();
  }
}
