import { useEffect } from "react";

import { recycleTokens } from "@/core/session/refresh/sessionRefresh";
import {
  startTokenRefreshService,
  stopTokenRefreshService,
} from "@/core/session/refresh/tokenRefresh";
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

    startTokenRefreshService(recycleTokens);

    return () => {
      stopTokenRefreshService();
    };
  }, [hasHydrated, shouldRefresh]);
}
