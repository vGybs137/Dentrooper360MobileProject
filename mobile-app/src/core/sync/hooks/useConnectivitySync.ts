import { useEffect } from "react";

import {
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
} from "@/core/security";

import {
  startConnectivitySync,
  stopConnectivitySync,
} from "../services/connectivitySync";

export function useConnectivitySync(options?: { paused?: boolean }) {
  const hasHydrated = useHasHydrated();
  const customerId = useCustomerId();
  const isAuthenticated = useIsAuthenticated();
  const paused = options?.paused ?? false;

  useEffect(() => {
    if (!hasHydrated || !customerId || !isAuthenticated || paused) {
      stopConnectivitySync();
      return;
    }

    startConnectivitySync(customerId);

    return () => {
      stopConnectivitySync();
    };
  }, [customerId, hasHydrated, isAuthenticated, paused]);
}
