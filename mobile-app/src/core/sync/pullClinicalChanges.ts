import { ApiError } from "@/core/api";

import { CLINICAL_PULL_PAGE_SIZE } from "./constants/sync.constants";
import { mergeSyncChanges } from "./mergeSyncChanges";
import { stripProfilePhotos } from "./stripProfilePhotos";
import type { MobilePullRequest, MobilePullResponse } from "./types";

const MAX_CLINICAL_PAGES = 10_000;

/**
 * Pulls every clinical page before WatermelonDB applies them.
 * The timestamp is the first page's snapshot. Later pages use a newer server
 * clock, and adopting that clock would skip rows changed while paging.
 */
export async function pullClinicalChanges(
  request: MobilePullRequest,
  pullPage: (request: MobilePullRequest) => Promise<MobilePullResponse>,
): Promise<MobilePullResponse> {
  const changes: MobilePullResponse["changes"] = {};
  let timestamp = 0;
  let capturedTimestamp = false;
  let appliedSyncScope: string | null = null;
  let scopeVersion: number | null = null;
  let patientAfterId: string | null = null;

  for (let pageIndex = 0; pageIndex < MAX_CLINICAL_PAGES; pageIndex += 1) {
    const page = await pullPage({
      ...request,
      limit: CLINICAL_PULL_PAGE_SIZE,
      includeProfilePhotos: false,
      patientAfterId,
    });

    if (!capturedTimestamp) {
      timestamp = page.timestamp;
      appliedSyncScope = page.appliedSyncScope ?? null;
      scopeVersion = page.scopeVersion ?? null;
      capturedTimestamp = true;
    }

    mergeSyncChanges(changes, stripProfilePhotos(page.changes));

    if (!page.hasMore || !page.nextPatientId) {
      return {
        timestamp,
        changes,
        appliedSyncScope,
        scopeVersion,
        hasMore: false,
        nextPatientId: null,
      };
    }

    if (page.nextPatientId === patientAfterId) {
      throw new ApiError("Patient page did not advance.", 500);
    }

    patientAfterId = page.nextPatientId;
  }

  throw new ApiError("Clinical pull did not finish.", 500);
}
