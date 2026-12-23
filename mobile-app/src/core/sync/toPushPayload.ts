import type { MobilePushRequest } from "./types";

export function toPushPayload(request: MobilePushRequest) {
  return {
    customer_id: request.customerId,
    last_pulled_at: request.lastPulledAt,
    changes: request.changes,
  };
}
