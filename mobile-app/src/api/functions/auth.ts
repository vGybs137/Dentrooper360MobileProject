import { ApiError } from "@/types/api";
import type {
  AuthSession,
  AuthUser,
  ClinicsList,
  LoginRequest,
  PairRequest,
  PairResponse,
  SwitchClinicRequest,
  UnpairClinicRequest,
} from "@/types/auth";
import { getOrCreateDeviceId } from "@/helpers/auth/deviceId";

import {
  mapAuthSession,
  mapAuthUser,
  mapClinicsResponse,
  mapPairResponse,
  mapPairSession,
  toLoginPayload,
  toPairPayload,
  toSwitchClinicPayload,
  toUnpairClinicPayload,
  type WireAuthSession,
  type WireAuthUser,
  type WireClinicsResponse,
  type WirePairResponse,
} from "@/helpers/auth/auth";
import { httpClient } from "../httpClient";
import {
  AUTH_CLINICS_PATH,
  AUTH_LOGIN_PATH,
  AUTH_LOGOUT_PATH,
  AUTH_ME_PATH,
  AUTH_PAIR_PATH,
  AUTH_REFRESH_PATH,
  AUTH_SWITCH_CLINIC_PATH,
  AUTH_UNPAIR_CLINIC_PATH,
} from "@/constants/auth";

export async function login(request: LoginRequest): Promise<AuthUser> {
  const response = await httpClient.post<WireAuthUser>(
    AUTH_LOGIN_PATH,
    toLoginPayload(request),
    { skipAuth: true },
  );

  return mapAuthUser({
    ...response.data,
    customer_id: response.data.customer_id ?? request.customerId,
  });
}

export async function refreshSession(options: {
  refreshToken: string;
}): Promise<AuthSession> {
  const deviceId = await getOrCreateDeviceId();
  const response = await httpClient.post<WireAuthSession>(
    AUTH_REFRESH_PATH,
    { refresh_token: options.refreshToken, device_id: deviceId },
    { skipAuth: true },
  );

  return mapAuthSession(response.data);
}

/**
 * Refresh HTTP for a stored clinic token. Does not write the active session.
 */
export async function refreshStoredClinicSession(
  refreshToken: string,
): Promise<AuthSession> {
  return refreshSession({ refreshToken });
}

/**
 * Mints a device access token for a stored clinic refresh token without
 * writing the active session. Used to unpair a clinic that is not active.
 */
export async function issueDeviceAccessToken(refreshToken: string): Promise<{
  accessToken: string;
  refreshToken: string;
}> {
  const session = await refreshStoredClinicSession(refreshToken);
  if (!session.accessToken) {
    throw new ApiError("No device access token was issued.", 401);
  }
  return {
    accessToken: session.accessToken,
    refreshToken: session.refreshToken || refreshToken,
  };
}

export async function revokeRefreshToken(token: string): Promise<void> {
  await httpClient.post(
    AUTH_LOGOUT_PATH,
    { refresh_token: token },
    { skipAuth: true },
  );
}

export async function pairDevice(request: PairRequest): Promise<{
  pairResponse: PairResponse;
  deviceSession: AuthSession;
}> {
  const response = await httpClient.post<WirePairResponse>(
    AUTH_PAIR_PATH,
    toPairPayload(request),
    { skipAuth: true },
  );

  return {
    pairResponse: mapPairResponse(response.data),
    deviceSession: mapPairSession(response.data),
  };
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
