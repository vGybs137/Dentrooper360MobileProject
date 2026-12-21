import { useAuthStore } from "../state/authStore";

export function useSyncScope(): string | null {
  return useAuthStore((state) => state.user?.syncScope ?? null);
}
