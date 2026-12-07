import { hydrateAuthStore, useAuthStore } from "@/stores";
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
import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import {
  clearClinicPendingRemoval,
  getOrCreateClinicRegistryEntry,
} from "@/database/ClinicRegistry";
import { synchronize } from "@/database/synchronize";
import { readAccessTokenCustomerId } from "@/database/readAccessTokenCustomerId";
import { getOrCreateDeviceId } from "@/helpers/auth/deviceId";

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
      "@/database/ClinicRegistry"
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
  return persistSession(session, undefined, { capturedCustomerId });
}

/**
 * Mints a device access token for a stored clinic refresh token without
 * writing the active session. Used to unpair a clinic that is not active.
 */
export async function issueDeviceAccessToken(refreshToken: string): Promise<{
  accessToken: string;
  refreshToken: string;
}> {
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
  await hydrateAuthStore();
  const store = useAuthStore.getState();
  const refreshToken = store.refreshToken;
  const customerId = store.customerId;

  // Best-effort sync before clearing; never block logout on sync/network failure.
  if (customerId) {
    try {
      await synchronize(customerId);
    } catch {
      // Continue to clear the local session.
    }
  }

  try {
    if (refreshToken) {
      await httpClient.post(
        AUTH_LOGOUT_PATH,
        { refresh_token: refreshToken },
        { skipAuth: true },
      );
    }
  } catch {
    // Server logout is best-effort; local session still clears.
  } finally {
    const { clearSession } = await import("@/security/session/sessionVault");
    await clearSession();
  }
}

export async function pairDevice(
  request: PairRequest,
  options?: { activate?: boolean },
): Promise<PairResponse> {
  const response = await httpClient.post<WirePairResponse>(
    AUTH_PAIR_PATH,
    toPairPayload(request),
    { skipAuth: true },
  );

  const pairResponse = mapPairResponse(response.data);
  const deviceSession = mapPairSession(response.data);

  const activate = options?.activate !== false;
  if (activate) {
    await persistSession(deviceSession, pairResponse.customerId);
    await clinicDatabaseManager.ensureActive(pairResponse.customerId);
  } else {
    // Add-clinic: keep the active device session and vault this clinic's refresh token.
    await getOrCreateClinicRegistryEntry(pairResponse.customerId);
    const { persistClinicRefreshToken } = await import(
      "@/security/vault/clinicRefreshTokenVault"
    );
    await persistClinicRefreshToken(
      pairResponse.customerId,
      deviceSession.refreshToken,
    );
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
