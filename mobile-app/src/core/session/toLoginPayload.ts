import type { LoginRequest } from "./types";

export function toLoginPayload(request: LoginRequest) {
  return {
    customer_id: request.customerId,
    username: request.username,
    password: request.password,
    device_id: request.deviceId ?? undefined,
  };
}
