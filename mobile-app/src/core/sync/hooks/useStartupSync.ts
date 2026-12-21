import { useQuery } from "@tanstack/react-query";

import {
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
} from "@/core/security";
import { canonicalCustomerId } from "@/shared";

import { synchronize } from "../synchronize";

export function useStartupSync(sessionValid: boolean) {
  const hasHydrated = useHasHydrated();
  const customerId = useCustomerId();
  const isAuthenticated = useIsAuthenticated();
  const syncCustomerId = canonicalCustomerId(customerId) ?? "";
  const shouldSync =
    hasHydrated && Boolean(syncCustomerId) && isAuthenticated && sessionValid;

  return useQuery({
    queryKey: ["sync", "startup", syncCustomerId] as const,
    queryFn: async () => {
      try {
        await synchronize(syncCustomerId);
        return true;
      } catch (error) {
        console.error("[ClinicSync] Failed to prepare clinic data", error);
        throw error;
      }
    },
    enabled: shouldSync,
    staleTime: 0,
    gcTime: 0,
    refetchOnMount: "always",
  });
}
