import { collectRefreshTokens } from "./collectRefreshTokens";
import type { DeviceCredentialSnapshot } from "./deviceCredentialSnapshot.types";

/**
 * Revokes every stored device refresh token, then deletes the vault copies
 * and the active session. A failed revoke does not keep the local copy.
 */
export async function wipeDeviceCredentials(deps: {
  loadSnapshot: () => Promise<DeviceCredentialSnapshot>;
  revoke: (token: string) => Promise<void>;
  clearClinicToken: (customerId: string) => Promise<void>;
  clearActiveSession: () => Promise<void>;
}): Promise<void> {
  const snapshot = await deps.loadSnapshot();
  const tokens = collectRefreshTokens(snapshot);

  for (const token of tokens) {
    try {
      await deps.revoke(token);
    } catch {
      // Server logout is best-effort. The local copy is still deleted.
    }
  }

  for (const customerId of snapshot.customerIds) {
    await deps.clearClinicToken(customerId);
  }

  await deps.clearActiveSession();
}
