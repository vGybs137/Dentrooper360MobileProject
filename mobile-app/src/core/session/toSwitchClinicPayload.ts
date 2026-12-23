import type { SwitchClinicRequest } from "./types";

export function toSwitchClinicPayload(request: SwitchClinicRequest) {
  return {
    customer_id: request.customerId,
    refresh_token: request.refreshToken ?? undefined,
    device_id: request.deviceId ?? undefined,
  };
}
