import { httpClient } from "@/core/api";

import { SYNC_MOBILE_PUSH_PATH } from "../constants/sync.constants";
import { toPushPayload } from "../toPushPayload";
import type { MobilePushRequest } from "../types";

export async function pushChanges(request: MobilePushRequest): Promise<void> {
  await httpClient.post(SYNC_MOBILE_PUSH_PATH, toPushPayload(request), {
    summarizeLogBody: true,
    withProviderSession: true,
  });
}
