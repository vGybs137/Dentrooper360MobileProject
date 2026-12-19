import { login as loginRequest } from "@/api/functions/auth";
import { hydrateAuthStore, useAuthStore } from "@/stores";
import type { AuthUser, LoginRequest } from "@/types/auth";

/**
 * Restores a saved device session when needed, then signs in the provider.
 * Invalid credentials must not recycle tokens: the HTTP login POST skips auth.
 */
export async function login(request: LoginRequest): Promise<AuthUser> {
  await hydrateAuthStore();
  if (!useAuthStore.getState().accessToken) {
    const { restoreSavedSession } = await import(
      "@/helpers/auth/sessionRefresh"
    );
    try {
      await restoreSavedSession();
    } catch {
      // Timeout or server error. The stored refresh token stays put.
    }
  }

  const user = await loginRequest(request);
  useAuthStore.getState().setUser(user);

  const customerId = user.customerId ?? request.customerId;
  if (customerId) {
    const { rememberClinicUserProfile } = await import(
      "@/database/ClinicRegistry"
    );
    await rememberClinicUserProfile(customerId, {
      fullName: user.fullName,
      email: user.email,
    });
  }

  return user;
}
