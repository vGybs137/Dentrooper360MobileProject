import {
  getOrCreateDeviceId,
  hydrateAuthStore,
  persistRegistrationRecoveryToken,
  readClinicRefreshToken,
  useAuthStore,
  useProviderSessionStore,
} from "@/core/security";
import { canonicalCustomerId, sameCustomerId } from "@/shared";

import { ClinicSwitchError } from "./ClinicSwitchError";
import { persistSession } from "./persistSession";
import { obtainClinicSession } from "./refresh/obtainClinicSession";
import { restoreSavedSession } from "./refresh/restoreSavedSession";

/**
 * Ensures `useAuthStore` holds a live device access token bound to `customerId`
 * before provider login. Handles cold-start restore on the active clinic as well
 * as switching device context after `mode=add` QR pairing or clinic removal.
 */
export async function ensureClinicDeviceSession(
  customerId: string,
): Promise<void> {
  const targetId = canonicalCustomerId(customerId) ?? customerId;
  await hydrateAuthStore();

  const initial = useAuthStore.getState();
  if (initial.accessToken && sameCustomerId(initial.customerId, targetId)) {
    return;
  }

  if (sameCustomerId(initial.customerId, targetId)) {
    try {
      await restoreSavedSession();
    } catch {
      // Transient error or cleared refresh token; fall through to clinic vault / recovery.
    }
    if (useAuthStore.getState().accessToken) {
      return;
    }
  } else {
    useProviderSessionStore.getState().clearSession();
  }

  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  const deviceId = await getOrCreateDeviceId();
  const storedRefresh = await readClinicRefreshToken(targetId);

  let obtained;
  try {
    obtained = await obtainClinicSession({
      customerId: targetId,
      refreshToken: storedRefresh,
      deviceId,
    });
  } catch (error) {
    if (error instanceof ClinicSwitchError) {
      return;
    }
    throw error;
  }

  await persistSession(obtained.session, targetId, { capturedEpoch });
  if (obtained.rotatedRecoveryToken) {
    await persistRegistrationRecoveryToken(
      targetId,
      obtained.rotatedRecoveryToken,
      capturedEpoch,
    );
  }

  // Clinical databases open only after operator login. Pairing keeps device
  // credentials and does not attach another operator's local store.
}
