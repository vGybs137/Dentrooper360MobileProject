import { rememberClinicUserProfile } from "@/core/database";
import { persistClinicRefreshToken, useAuthStore } from "@/core/security";

/**
 * Keep the active clinic switchable from this device: store its refresh token
 * in the per-clinic vault and remember the signed-in user's profile in the
 * clinic registry.
 *
 * The token and session epoch must be captured synchronously, before the first
 * await, so a session change during the writes is rejected by the vault.
 */
export async function rememberActiveClinicSession(
  customerId: string,
  profile: { fullName?: string | null; email?: string | null },
): Promise<void> {
  const { refreshToken, sessionEpoch } = useAuthStore.getState();
  if (refreshToken) {
    await persistClinicRefreshToken(customerId, refreshToken, sessionEpoch);
  }
  await rememberClinicUserProfile(customerId, profile);
}
