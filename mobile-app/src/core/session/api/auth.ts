import { hydrateAuthStore, useAuthStore } from "@/stores";
import { ApiError } from "@/core/api/types";
import type {
  AuthSession,
  AuthUser,
  ClinicsList,
  LoginRequest,
  PairRequest,
  PairResponse,
  SwitchClinicRequest,
  UnpairClinicRequest,
} from "@/core/session/types";
import { clinicDatabaseManager } from "@/core/database/ClinicDatabaseManager";
import {
  clearClinicPendingRemoval,
  getOrCreateClinicRegistryEntry,
} from "@/core/database/ClinicRegistry";
import { readAccessTokenCustomerId } from "@/core/database/readAccessTokenCustomerId";
import { getOrCreateDeviceId } from "@/core/security/pairing/deviceId";

import {
  mapAuthSession,
  mapAuthUser,
  mapClinicsResponse,
  mapPairResponse,
  mapPairSession,
  persistSession,
  toLoginPayload,
  toPairPayload,
  toSwitchClinicPayload,
  toUnpairClinicPayload,
  type WireAuthSession,
  type WireAuthUser,
  type WireClinicsResponse,
  type WirePairResponse,
} from "@/core/session/auth";
import { httpClient } from "@/core/api/httpClient";
import {
  AUTH_CLINICS_PATH,
  AUTH_LOGIN_PATH,
  AUTH_ME_PATH,
  AUTH_PAIR_PATH,
  AUTH_REFRESH_PATH,
  AUTH_SWITCH_CLINIC_PATH,
  AUTH_UNPAIR_CLINIC_PATH,
  CredentialWriteRejectedError,
} from "@/core/security";

/** Callers restore the saved session first; the login endpoint requires an access token. */
export async function login(request: LoginRequest): Promise<AuthUser> {
  const response = await httpClient.post<WireAuthUser>(
    AUTH_LOGIN_PATH,
    toLoginPayload(request),
  );

  const user = mapAuthUser({
    ...response.data,
    customer_id: response.data.customer_id ?? request.customerId,
  });
  useAuthStore.getState().setUser(user);

  const customerId = user.customerId ?? request.customerId;
  if (customerId) {
    const { rememberClinicUserProfile } = await import(
      "@/core/database/ClinicRegistry"
    );
    await rememberClinicUserProfile(customerId, {
      fullName: user.fullName,
      email: user.email,
    });
  }

  return user;
}

export async function refreshSession(options?: {
  refreshToken?: string;
  capturedCustomerId?: string | null;
}): Promise<AuthSession> {
  await hydrateAuthStore();
  const capturedEpoch = useAuthStore.getState().sessionEpoch;
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const refreshToken =
    options?.refreshToken ?? useAuthStore.getState().refreshToken;
  if (!refreshToken) {
    throw new ApiError("No refresh token is stored.", 401);
  }

  const capturedCustomerId =
    options?.capturedCustomerId !== undefined
      ? options.capturedCustomerId
      : readAccessTokenCustomerId(refreshToken);

  const deviceId = await getOrCreateDeviceId();

  const response = await httpClient.post<WireAuthSession>(
    AUTH_REFRESH_PATH,
    { refresh_token: refreshToken, device_id: deviceId },
    { skipAuth: true },
  );

  const session = mapAuthSession(response.data);
  return persistSession(session, undefined, {
    capturedCustomerId,
    capturedEpoch,
  });
}

/**
 * Mints a device access token for a stored clinic refresh token without
 * writing the active session. Used to unpair a clinic that is not active.
 */
export async function issueDeviceAccessToken(refreshToken: string): Promise<{
  accessToken: string;
  refreshToken: string;
}> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }

  const deviceId = await getOrCreateDeviceId();
  const response = await httpClient.post<WireAuthSession>(
    AUTH_REFRESH_PATH,
    { refresh_token: refreshToken, device_id: deviceId },
    { skipAuth: true },
  );
  const session = mapAuthSession(response.data);
  if (!session.accessToken) {
    throw new ApiError("No device access token was issued.", 401);
  }
  return {
    accessToken: session.accessToken,
    refreshToken: session.refreshToken || refreshToken,
  };
}

export async function logout(): Promise<void> {
  useAuthStore.getState().beginLogout();
  try {
    await hydrateAuthStore();
    const { completeDeviceLogout } = await import("@/core/session/deviceLogout");
    await completeDeviceLogout();
  } finally {
    const { isLogoutPending } = await import(
      "@/core/security/session/logoutPending"
    );
    if (!(await isLogoutPending())) {
      useAuthStore.getState().endLogout();
    }
  }
}

export async function pairDevice(
  request: PairRequest,
  options?: { activate?: boolean },
): Promise<PairResponse> {
  if (useAuthStore.getState().logoutInProgress) {
    throw new CredentialWriteRejectedError(null);
  }
  const capturedEpoch = useAuthStore.getState().sessionEpoch;

  const response = await httpClient.post<WirePairResponse>(
    AUTH_PAIR_PATH,
    toPairPayload(request),
    { skipAuth: true },
  );

  const pairResponse = mapPairResponse(response.data);
  const deviceSession = mapPairSession(response.data);

  const activate = options?.activate !== false;
  if (activate) {
    await persistSession(deviceSession, pairResponse.customerId, {
      capturedEpoch,
    });
    await clinicDatabaseManager.ensureActive(pairResponse.customerId);
  } else {
    // Add-clinic: keep the active device session and vault this clinic's refresh token.
    await getOrCreateClinicRegistryEntry(pairResponse.customerId);
    const { persistClinicRefreshToken } = await import(
      "@/core/security/vault/clinicRefreshTokenVault"
    );
    const saved = await persistClinicRefreshToken(
      pairResponse.customerId,
      deviceSession.refreshToken,
      capturedEpoch,
    );
    if (!saved) {
      const { revokeRefreshTokenBestEffort } = await import(
        "@/core/security/session/revokeRefreshToken"
      );
      await revokeRefreshTokenBestEffort(deviceSession.refreshToken);
      throw new CredentialWriteRejectedError(deviceSession.refreshToken || null);
    }
  }

  await clearClinicPendingRemoval(pairResponse.customerId);

  return pairResponse;
}

export async function getCurrentUser(): Promise<AuthUser> {
  const response = await httpClient.get<WireAuthUser>(AUTH_ME_PATH);
  return mapAuthUser(response.data);
}

export async function listClinics(): Promise<ClinicsList> {
  const deviceId = await getOrCreateDeviceId();
  const response = await httpClient.get<WireClinicsResponse>(AUTH_CLINICS_PATH, {
    params: { device_id: deviceId },
  });
  return mapClinicsResponse(response.data);
}

export async function switchClinicSession(
  request: SwitchClinicRequest,
): Promise<AuthSession> {
  const response = await httpClient.post<WireAuthSession>(
    AUTH_SWITCH_CLINIC_PATH,
    toSwitchClinicPayload(request),
  );

  return mapAuthSession(response.data);
}

export async function unpairClinic(
  request: UnpairClinicRequest,
  accessToken?: string | null,
): Promise<void> {
  if (accessToken) {
    await httpClient.post(
      AUTH_UNPAIR_CLINIC_PATH,
      toUnpairClinicPayload(request),
      {
        skipAuth: true,
        headers: { Authorization: `Bearer ${accessToken}` },
      },
    );
    return;
  }

  await httpClient.post(
    AUTH_UNPAIR_CLINIC_PATH,
    toUnpairClinicPayload(request),
  );
}
