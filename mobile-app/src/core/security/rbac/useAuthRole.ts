import { useAuthStore } from "../state/authStore";

export function useAuthRole(): string | null {
  return useAuthStore((state) => state.user?.roleName ?? null);
}
