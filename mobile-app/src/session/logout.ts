import { hydrateAuthStore, useAuthStore } from "@/stores";

export async function logout(): Promise<void> {
  useAuthStore.getState().beginLogout();
  try {
    await hydrateAuthStore();
    const { completeDeviceLogout } = await import("@/session/deviceLogout");
    await completeDeviceLogout();
  } finally {
    const { isLogoutPending } = await import(
      "@/security/session/logoutPending"
    );
    if (!(await isLogoutPending())) {
      useAuthStore.getState().endLogout();
    }
  }
}
