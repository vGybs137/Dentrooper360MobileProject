import { httpClient } from "@/core/api";
import { AUTH_ME_PATH, type AuthUser } from "@/core/security";

import type { WireAuthUser } from "../authWire.types";
import { mapAuthUser } from "../mapAuthUser";

export async function getCurrentUser(): Promise<AuthUser> {
  const response = await httpClient.get<WireAuthUser>(AUTH_ME_PATH);
  return mapAuthUser(response.data);
}
