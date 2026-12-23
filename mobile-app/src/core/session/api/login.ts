import { httpClient } from "@/core/api";
import { rememberClinicUserProfile } from "@/core/database";
import { AUTH_LOGIN_PATH, useAuthStore, type AuthUser } from "@/core/security";

import type { WireAuthUser } from "../authWire.types";
import { mapAuthUser } from "../mapAuthUser";
import { toLoginPayload } from "../toLoginPayload";
import type { LoginRequest } from "../types";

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
    await rememberClinicUserProfile(customerId, {
      fullName: user.fullName,
      email: user.email,
    });
  }

  return user;
}
