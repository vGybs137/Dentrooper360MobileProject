import { httpClient } from "@/core/api";
import { AUTH_SWITCH_CLINIC_PATH, type AuthSession } from "@/core/security";

import type { WireAuthSession } from "../authWire.types";
import { mapAuthSession } from "../mapAuthSession";
import { toSwitchClinicPayload } from "../toSwitchClinicPayload";
import type { SwitchClinicRequest } from "../types";

export async function switchClinicSession(
  request: SwitchClinicRequest,
): Promise<AuthSession> {
  const response = await httpClient.post<WireAuthSession>(
    AUTH_SWITCH_CLINIC_PATH,
    toSwitchClinicPayload(request),
  );

  return mapAuthSession(response.data);
}
