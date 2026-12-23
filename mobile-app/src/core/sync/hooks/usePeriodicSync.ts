import { useEffect } from "react";

import {
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
} from "@/core/security";

import { startPeriodicSync, stopPeriodicSync } from "../services/periodicSync";

export function usePeriodicSync(options?: { paused?: boolean }) {
  const hasHydrated = useHasHydrated();
  const customerId = useCustomerId();
  const isAuthenticated = useIsAuthenticated();
  const paused = options?.paused ?? false;

  useEffect(() => {
    if (!hasHydrated || !customerId || !isAuthenticated || paused) {
      stopPeriodicSync();
      return;
    }

    startPeriodicSync(customerId);

    return () => {
      stopPeriodicSync();
    };
  }, [customerId, hasHydrated, isAuthenticated, paused]);
}
