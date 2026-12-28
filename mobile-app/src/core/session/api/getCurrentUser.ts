import { httpClient } from "@/core/api";
import { AUTH_ME_PATH, type AuthUser } from "@/core/security";

import type { WireAuthUser } from "../authWire.types";
import { mapAuthUser } from "../mapAuthUser";

/** Validates the provider session with the server and returns its provider. */
export async function getCurrentUser(): Promise<AuthUser> {
  const response = await httpClient.get<WireAuthUser>(AUTH_ME_PATH, {
    withProviderSession: true,
  });
  return mapAuthUser(response.data);
}
