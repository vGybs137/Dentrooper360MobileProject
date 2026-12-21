import { useQuery } from "@tanstack/react-query";

import { ApiError } from "@/core/api";
import {
  useAuthStore,
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
  type AuthUser,
} from "@/core/security";
import {
  AUTH_ME_QUERY_KEY,
  isTerminalRefreshFailure,
  refreshSession,
} from "@/core/session";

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
      throw new ApiError("Session has no user profile.", 401);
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
    queryKey: AUTH_ME_QUERY_KEY,
    queryFn: validateSession,
    enabled: shouldValidate,
    retry: (failureCount, error) =>
      !isTerminalRefreshFailure(error) && failureCount < 2,
  });
}
