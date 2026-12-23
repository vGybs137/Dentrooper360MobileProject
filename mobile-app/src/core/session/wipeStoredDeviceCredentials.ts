import {
  loadClinicRegistry,
} from "@/core/database";
import {
  clearClinicRefreshToken,
  clearSessionWithinLock,
  readClinicRefreshToken,
  readStoredRefreshToken,
  revokeRefreshTokenBestEffort,
  useAuthStore,
  wipeDeviceCredentials,
  withSessionWriteLock,
  type DeviceCredentialSnapshot,
} from "@/core/security";
import { canonicalCustomerId } from "@/shared";

async function loadCredentialSnapshot(): Promise<DeviceCredentialSnapshot> {
  const registry = await loadClinicRegistry();
  const customerIds = new Set<string>();

  for (const id of Object.keys(registry.clinics)) {
    const canonical = canonicalCustomerId(id);
    if (canonical) {
      customerIds.add(canonical);
    }
  }

  const activeCustomerId = canonicalCustomerId(
    useAuthStore.getState().customerId,
  );
  if (activeCustomerId) {
    customerIds.add(activeCustomerId);
  }

  const clinicTokens: Record<string, string | null> = {};
  for (const customerId of customerIds) {
    clinicTokens[customerId] = await readClinicRefreshToken(customerId);
  }

  return {
    customerIds: [...customerIds],
    clinicTokens,
    activeToken: useAuthStore.getState().refreshToken,
    storedActiveToken: await readStoredRefreshToken(),
  };
}

export async function wipeStoredDeviceCredentials(): Promise<void> {
  await withSessionWriteLock(() =>
    wipeDeviceCredentials({
      loadSnapshot: loadCredentialSnapshot,
      revoke: revokeRefreshTokenBestEffort,
      clearClinicToken: clearClinicRefreshToken,
      clearActiveSession: () => clearSessionWithinLock(),
    }),
  );
}
