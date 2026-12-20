import { ApiError } from "@/core/api/types";

/** Status codes worth one automatic sync retry. 409 is handled separately. */
const TRANSIENT_SYNC_STATUSES = new Set([0, 408, 429, 502, 503, 504]);

export function isTransientSyncError(error: unknown): boolean {
  return (
    error instanceof ApiError && TRANSIENT_SYNC_STATUSES.has(error.status)
  );
}
