import { loadClinicRegistry } from "@/core/database";
import {
  archiveClinicRefreshToken,
  CredentialWriteRejectedError,
  useAuthStore,
  type AuthSession,
} from "@/core/security";
import { canonicalCustomerId } from "@/shared";

/**
 * Archives a refresh whose clinic or session generation is no longer current.
 * The rotated token is stored in the captured clinic's vault when that clinic is
 * still registered. The result is never returned, so callers cannot consume a
 * session that mixes registrations or generations.
 */
export async function handleStaleSessionWrite(
  session: AuthSession,
  capturedCustomerId: string | null | undefined,
  _capturedEpoch: number,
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
    const saved = await archiveClinicRefreshToken(
      normalizedCaptured,
      session.refreshToken,
    );
    if (!saved) {
      throw new CredentialWriteRejectedError(session.refreshToken || null);
    }
  }

  throw new CredentialWriteRejectedError(null);
}
