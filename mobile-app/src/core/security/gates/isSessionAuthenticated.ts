import { useAuthStore } from "../state/authStore";

export function isSessionAuthenticated(): boolean {
  const { accessToken, user } = useAuthStore.getState();
  return Boolean(accessToken && user);
}
