import { useEffect } from "react";

import {
  useHasHydrated,
  useIsAuthenticated,
  useOfflineAccessGranted,
} from "@/core/security";

import { recycleTokens } from "../refresh/sessionRefresh";
import {
  startTokenRefreshService,
  stopTokenRefreshService,
} from "../refresh/tokenRefresh";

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
