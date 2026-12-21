import {
  hydrateAuthStore,
  isLogoutPending,
  useAuthStore,
} from "@/core/security";

export async function logout(): Promise<void> {
  useAuthStore.getState().beginLogout();
  try {
    await hydrateAuthStore();
    const { completeDeviceLogout } = await import("../completeDeviceLogout");
    await completeDeviceLogout();
  } finally {
    if (!(await isLogoutPending())) {
      useAuthStore.getState().endLogout();
    }
  }
}
