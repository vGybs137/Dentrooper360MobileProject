import { canonicalCustomerId, sameCustomerId } from "@/helpers/auth/customerId";
import {
  commitCredentialWrite,
  CredentialWriteRejectedError,
  shouldDiscardStaleRefresh,
  withSessionWriteLock,
} from "@/core/security";
import { userForDeviceSession } from "@/core/session/sessionUser";
import { revokeRefreshTokenBestEffort } from "@/core/security/session/revokeRefreshToken";
import { hydrateAuthStore, useAuthStore } from "@/stores";
import type {
  AuthSession,
  AuthUser,
  ClinicMembership,
  ClinicsList,
  LoginRequest,
  SwitchClinicRequest,
  UnpairClinicRequest,
} from "@/core/session/types";

export type WireAuthUser = {
  id: string;
  customer_id?: string | null;
  full_name: string;
  email: string | null;
  currency_symbol: string | null;
  color: number | null;
  sync_scope?: string | null;
  scope_version?: number | null;
  role_name?: string | null;
};

export type WireAuthSession = {
  access_token: string;
  refresh_token: string;
  expires_at: string;
  user?: WireAuthUser | null;
};

export type { WirePairResponse } from "@/features/onboarding/api/pairPayload";
export { mapPairResponse, mapPairSession, toPairPayload } from "@/features/onboarding/api/pairPayload";

export type WireClinicMembership = {
  customer_id: string;
  provider_id: string;
  clinic_display_name: string | null;
  sync_scope: string;
  scope_version: number;
  role_name?: string | null;
  is_active: boolean;
};

export type WireClinicsResponse = {
  active_customer_id: string;
  clinics: WireClinicMembership[];
};

export function mapAuthUser(user: WireAuthUser): AuthUser {
  return {
    id: user.id,
    customerId: canonicalCustomerId(user.customer_id),
    fullName: user.full_name,
    email: user.email ?? null,
    currencySymbol: user.currency_symbol ?? null,
    color: user.color,
    syncScope: user.sync_scope ?? null,
    scopeVersion: user.scope_version ?? null,
    roleName: user.role_name ?? null,
  };
}

export function mapAuthSession(session: WireAuthSession): AuthSession {
  return {
    accessToken: session.access_token,
    refreshToken: session.refresh_token,
    expiresAt: new Date(session.expires_at),
    user: session.user ? mapAuthUser(session.user) : null,
  };
}

export function mapClinicMembership(
  clinic: WireClinicMembership,
): ClinicMembership {
  return {
    customerId: canonicalCustomerId(clinic.customer_id) ?? clinic.customer_id,
    providerId: clinic.provider_id,
    clinicDisplayName: clinic.clinic_display_name,
    syncScope: clinic.sync_scope,
    scopeVersion: clinic.scope_version,
    roleName: clinic.role_name ?? null,
    isActive: clinic.is_active,
  };
}

export function mapClinicsResponse(response: WireClinicsResponse): ClinicsList {
  return {
    activeCustomerId:
      canonicalCustomerId(response.active_customer_id) ??
      response.active_customer_id,
    clinics: response.clinics.map(mapClinicMembership),
  };
}

export function toLoginPayload(request: LoginRequest) {
  return {
    customer_id: request.customerId,
    username: request.username,
    password: request.password,
    device_id: request.deviceId ?? undefined,
  };
}

export function toSwitchClinicPayload(request: SwitchClinicRequest) {
  return {
    customer_id: request.customerId,
    refresh_token: request.refreshToken ?? undefined,
    device_id: request.deviceId ?? undefined,
  };
}

export function toUnpairClinicPayload(request: UnpairClinicRequest) {
  return {
    customer_id: request.customerId,
    device_id: request.deviceId,
    refresh_token: request.refreshToken ?? undefined,
  };
}

export async function persistSession(
  session: AuthSession,
  customerId?: string | null,
  options?: { capturedCustomerId?: string | null; capturedEpoch?: number },
): Promise<AuthSession> {
  const capturedEpoch =
    options?.capturedEpoch ?? useAuthStore.getState().sessionEpoch;

  return withSessionWriteLock(() => {
    const state = useAuthStore.getState();
    return commitCredentialWrite({
      logoutInProgress: state.logoutInProgress,
      sessionEpoch: state.sessionEpoch,
      capturedEpoch,
      refreshToken: session.refreshToken || null,
      revoke: revokeRefreshTokenBestEffort,
      commit: () =>
        writeSession(
          session,
          customerId,
          options?.capturedCustomerId,
          capturedEpoch,
        ),
    });
  });
}

async function writeSession(
  session: AuthSession,
  customerId: string | null | undefined,
  capturedCustomerId: string | null | undefined,
  capturedEpoch: number,
): Promise<AuthSession> {
  await hydrateAuthStore();

  const store = useAuthStore.getState();
  if (
    store.logoutInProgress ||
    store.sessionEpoch !== capturedEpoch
  ) {
    throw new CredentialWriteRejectedError(session.refreshToken || null);
  }

  if (shouldDiscardStaleRefresh(store.customerId, capturedCustomerId)) {
    return {
      accessToken: store.accessToken ?? session.accessToken,
      refreshToken: store.refreshToken ?? session.refreshToken,
      expiresAt: store.expiresAt ? new Date(store.expiresAt) : session.expiresAt,
      user: store.user,
    };
  }

  const previousCustomerId = store.customerId;
  const previousRefresh = store.refreshToken;
  const resolvedCustomerId =
    canonicalCustomerId(session.user?.customerId) ??
    canonicalCustomerId(customerId);
  const customerChanged = Boolean(
    previousCustomerId &&
      resolvedCustomerId &&
      !sameCustomerId(previousCustomerId, resolvedCustomerId),
  );
  const merged: AuthSession = {
    ...session,
    user: userForDeviceSession(session.user, store.user, customerChanged),
  };

  if (customerChanged && previousCustomerId && previousRefresh) {
    const { persistClinicRefreshToken } = await import(
      "@/core/security/vault/clinicRefreshTokenVault"
    );
    const savedPrevious = await persistClinicRefreshToken(
      previousCustomerId,
      previousRefresh,
      capturedEpoch,
    );
    if (!savedPrevious) {
      throw new CredentialWriteRejectedError(session.refreshToken || null);
    }
  }

  if (resolvedCustomerId) {
    store.setCustomerId(resolvedCustomerId);
  } else if (customerId !== undefined) {
    store.setCustomerId(customerId);
  }

  store.setSession(merged);

  if (resolvedCustomerId && merged.user) {
    const { rememberClinicUserProfile } = await import(
      "@/core/database/ClinicRegistry"
    );
    await rememberClinicUserProfile(resolvedCustomerId, {
      fullName: merged.user.fullName,
      email: merged.user.email,
    });
  }

  const { persistRefreshTokenSecurely } = await import(
    "@/core/security/vault/refreshTokenVault"
  );
  const savedActive = await persistRefreshTokenSecurely(
    merged.refreshToken,
    capturedEpoch,
  );
  if (!savedActive) {
    throw new CredentialWriteRejectedError(merged.refreshToken || null);
  }

  if (resolvedCustomerId) {
    const { persistClinicRefreshToken } = await import(
      "@/core/security/vault/clinicRefreshTokenVault"
    );
    const savedClinic = await persistClinicRefreshToken(
      resolvedCustomerId,
      merged.refreshToken,
      capturedEpoch,
    );
    if (!savedClinic) {
      throw new CredentialWriteRejectedError(merged.refreshToken || null);
    }
  }

  return merged;
}
