import { loadClinicRegistry } from "@/core/database";
import {
  CredentialWriteRejectedError,
  persistClinicRefreshToken,
  useAuthStore,
  type AuthSession,
} from "@/core/security";
import { canonicalCustomerId } from "@/shared";

/**
 * Handles a refresh response whose clinic is no longer the active clinic.
 * Preserves the rotated refresh token in the clinic's vault when the clinic is
 * still registered on this device; rejects (triggering server revocation) when
 * the clinic was removed or wiped.
 */
export async function handleStaleSessionWrite(
  session: AuthSession,
  capturedCustomerId: string | null | undefined,
  capturedEpoch: number,
): Promise<AuthSession> {
  const store = useAuthStore.getState();
  const normalizedCaptured = canonicalCustomerId(capturedCustomerId);

  if (!normalizedCaptured || store.logoutInProgress) {
    throw new CredentialWriteRejectedError(session.refreshToken || null);
  }

  const registry = await loadClinicRegistry();
  const entry = registry.clinics[normalizedCaptured];
  if (!entry || entry.pendingRemoval === true) {
    throw new CredentialWriteRejectedError(session.refreshToken || null);
  }

  if (session.refreshToken) {
    const saved = await persistClinicRefreshToken(
      normalizedCaptured,
      session.refreshToken,
      capturedEpoch,
    );
    if (!saved) {
      throw new CredentialWriteRejectedError(session.refreshToken || null);
    }
  }

  return {
    accessToken: store.accessToken ?? session.accessToken,
    refreshToken: store.refreshToken ?? session.refreshToken,
    expiresAt: store.expiresAt ? new Date(store.expiresAt) : session.expiresAt,
    user: store.user,
  };
}
