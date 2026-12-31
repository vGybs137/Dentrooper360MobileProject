import { useQuery } from "@tanstack/react-query";

import { ApiError } from "@/core/api";
import {
  forgetProviderSession,
  useAuthStore,
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
  type AuthUser,
} from "@/core/security";
import {
  AUTH_ME_QUERY_KEY,
  getCurrentUser,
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
 * Confirms the device is still paired by refreshing its session, then validates
 * the provider session with GET /api/auth/me. A rejected provider session signs
 * the provider out through the API client; a network or server error keeps the
 * provider saved at login.
 */
async function validateSession(): Promise<AuthUser> {
  try {
    await refreshSession();
    const user = await getCurrentUser();
    const saved = useAuthStore.getState().user;
    if (!saved || saved.id !== user.id || saved.operatorId !== user.operatorId) {
      await forgetProviderSession(useAuthStore.getState().customerId);
      throw new ApiError("The provider session belongs to another operator.", 401);
    }

    useAuthStore.getState().setUser(user);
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
