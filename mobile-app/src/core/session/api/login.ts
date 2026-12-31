import { ApiError, httpClient } from "@/core/api";
import { rememberClinicUserProfile } from "@/core/database";
import {
  AUTH_LOGIN_PATH,
  establishProviderSession,
  useProviderSessionStore,
  type AuthUser,
} from "@/core/security";

import type { WireAuthUser } from "../authWire.types";
import { mapAuthUser } from "../mapAuthUser";
import { mapProviderSession } from "../mapProviderSession";
import { toLoginPayload } from "../toLoginPayload";
import type { LoginRequest } from "../types";

/**
 * Provider sign-in on the paired device. Callers restore the device session first;
 * the login endpoint requires the device access token. Stores the issued provider
 * session; device credentials are unchanged.
 */
export async function login(request: LoginRequest): Promise<AuthUser> {
  const capturedGeneration = useProviderSessionStore.getState().generation;
  const response = await httpClient.post<WireAuthUser>(
    AUTH_LOGIN_PATH,
    toLoginPayload(request),
  );

  let user;
  try {
    user = mapAuthUser({
      ...response.data,
      customer_id: response.data.customer_id ?? request.customerId,
    });
  } catch {
    throw new ApiError("The server did not return a valid operator identity.", 502);
  }
  const providerSession = mapProviderSession(response.data, request.customerId);
  if (!providerSession) {
    throw new ApiError("The server did not issue a provider session.", 502);
  }

  await establishProviderSession(user, providerSession, capturedGeneration);

  const customerId = user.customerId ?? request.customerId;
  if (customerId) {
    await rememberClinicUserProfile(customerId, {
      fullName: user.fullName,
      email: user.email,
    });
  }

  return user;
}
