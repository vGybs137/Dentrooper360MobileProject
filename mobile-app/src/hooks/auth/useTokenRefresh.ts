import { useEffect } from "react";

import {
  startTokenRefreshService,
  stopTokenRefreshService,
} from "@/services/tokenRefresh";
import {
  useHasHydrated,
  useIsAuthenticated,
  useOfflineAccessGranted,
} from "@/stores";

export function useTokenRefresh() {
  const hasHydrated = useHasHydrated();
  const isAuthenticated = useIsAuthenticated();
  const offlineAccessGranted = useOfflineAccessGranted();
  const shouldRefresh = isAuthenticated || offlineAccessGranted;

  useEffect(() => {
    if (!hasHydrated || !shouldRefresh) {
      stopTokenRefreshService();
      return;
    }

    startTokenRefreshService();

    return () => {
      stopTokenRefreshService();
    };
  }, [hasHydrated, shouldRefresh]);
}
