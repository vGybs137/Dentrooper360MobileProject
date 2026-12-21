import { schema } from "@/core/database";

import type { MobilePullRequest } from "./types";

export function toPullPayload(request: MobilePullRequest) {
  return {
    customer_id: request.customerId,
    last_pulled_at: request.lastPulledAt,
    schema_version: request.schemaVersion ?? schema.version,
    migration: request.migration,
    ...(request.limit != null ? { limit: request.limit } : {}),
    ...(request.patientAfterId
      ? { patient_after_id: request.patientAfterId }
      : {}),
    ...(request.includeProfilePhotos != null
      ? { include_profile_photos: request.includeProfilePhotos }
      : {}),
  };
}
