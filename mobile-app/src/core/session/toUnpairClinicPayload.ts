import type { UnpairClinicRequest } from "./types";

export function toUnpairClinicPayload(request: UnpairClinicRequest) {
  return {
    customer_id: request.customerId,
    device_id: request.deviceId,
    refresh_token: request.refreshToken ?? undefined,
  };
}
