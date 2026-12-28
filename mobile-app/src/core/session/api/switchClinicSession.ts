import { httpClient } from "@/core/api";
import {
  AUTH_SWITCH_CLINIC_PATH,
  readClinicRefreshToken,
  type AuthSession,
} from "@/core/security";

import type { WireAuthSession } from "../authWire.types";
import { ClinicSwitchError } from "../ClinicSwitchError";
import { mapAuthSession } from "../mapAuthSession";
import { sessionMessagesBinding } from "../sessionMessagesBinding";
import { toSwitchClinicPayload } from "../toSwitchClinicPayload";
import type { SwitchClinicRequest } from "../types";

/**
 * Exchanges the target clinic's own device refresh token for its session. The
 * server requires that token, so a clinic this device never paired with cannot
 * be entered with the current clinic's credentials.
 */
export async function switchClinicSession(
  request: SwitchClinicRequest,
): Promise<AuthSession> {
  const refreshToken =
    request.refreshToken ?? (await readClinicRefreshToken(request.customerId));
  if (!refreshToken) {
    throw new ClinicSwitchError(
      sessionMessagesBinding.get().clinicSessionRequired(),
    );
  }

  const response = await httpClient.post<WireAuthSession>(
    AUTH_SWITCH_CLINIC_PATH,
    toSwitchClinicPayload({ ...request, refreshToken }),
  );

  return mapAuthSession(response.data);
}
