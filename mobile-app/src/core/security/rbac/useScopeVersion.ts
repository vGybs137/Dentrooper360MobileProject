import { useAuthStore } from "../state/authStore";

export function useScopeVersion(): number | null {
  return useAuthStore((state) => state.user?.scopeVersion ?? null);
}
