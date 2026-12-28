import { httpClient } from "@/core/api";

import { SYNC_MOBILE_PULL_PATH } from "../constants/sync.constants";
import { mapPullChanges } from "../mapPullChanges";
import { toPullPayload } from "../toPullPayload";
import type { MobilePullRequest, MobilePullResponse } from "../types";
import type { WireMobilePullResponse } from "../wireSync.types";

export async function pullChanges(
  request: MobilePullRequest,
): Promise<MobilePullResponse> {
  const response = await httpClient.post<WireMobilePullResponse>(
    SYNC_MOBILE_PULL_PATH,
    toPullPayload(request),
    { summarizeLogBody: true, withProviderSession: true },
  );

  return {
    timestamp: response.data.timestamp,
    changes: mapPullChanges(response.data.changes),
    appliedSyncScope: response.data.appliedSyncScope ?? null,
    scopeVersion: response.data.scopeVersion ?? null,
    hasMore: response.data.hasMore === true,
    nextPatientId: response.data.nextPatientId ?? null,
  };
}
