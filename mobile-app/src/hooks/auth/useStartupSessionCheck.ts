import { useQuery } from "@tanstack/react-query";

import { refreshSession } from "@/core/session";
import { queryKeys } from "@/constants/queryKeys";
import { isTerminalRefreshFailure } from "@/core/session/refresh/refreshFailure";
import {
  useAuthStore,
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
} from "@/stores";
import { ApiError } from "@/core/api/types";
import type { AuthUser } from "@/core/session/types";

function cachedUserOrThrow(error: unknown): AuthUser {
  const cached = useAuthStore.getState().user;
  if (cached) {
    return cached;
  }

  throw error;
}

/**
 * Confirms the device is still paired by refreshing its session.
 * The provider saved at login stays; this does not call GET /api/auth/me.
 */
async function validateSession(): Promise<AuthUser> {
  try {
    const session = await refreshSession();
    const user = session.user ?? useAuthStore.getState().user;
    if (!user) {
      throw new ApiError("No provider is stored for this device session.", 401);
    }

    return user;
  } catch (error) {
    if (!isTerminalRefreshFailure(error)) {
      return cachedUserOrThrow(error);
    }

    throw error;
  }
}

export function useStartupSessionCheck() {
  const hasHydrated = useHasHydrated();
  const customerId = useCustomerId();
  const isAuthenticated = useIsAuthenticated();
  const shouldValidate = hasHydrated && Boolean(customerId) && isAuthenticated;

  return useQuery({
    queryKey: queryKeys.auth.me,
    queryFn: validateSession,
    enabled: shouldValidate,
    retry: (failureCount, error) =>
      !isTerminalRefreshFailure(error) && failureCount < 2,
  });
}
