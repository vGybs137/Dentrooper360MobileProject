import type {
  MobilePullRequest,
  MobilePullResponse,
  MobilePushRequest,
} from "@/core/sync/types";

import {
  mapPullChanges,
  toPullPayload,
  toPushPayload,
  type WireMobilePullResponse,
} from "@/core/sync/sync";
import { httpClient } from "@/core/api/httpClient";
import { SYNC_MOBILE_PULL_PATH, SYNC_MOBILE_PUSH_PATH } from "@/core/sync/constants/sync";

export async function pullChanges(
  request: MobilePullRequest,
): Promise<MobilePullResponse> {
  const response = await httpClient.post<WireMobilePullResponse>(
    SYNC_MOBILE_PULL_PATH,
    toPullPayload(request),
    { summarizeLogBody: true },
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

export async function pushChanges(request: MobilePushRequest): Promise<void> {
  await httpClient.post(SYNC_MOBILE_PUSH_PATH, toPushPayload(request), {
    summarizeLogBody: true,
  });
}
