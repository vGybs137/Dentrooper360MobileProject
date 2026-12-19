import type {
  MobilePullRequest,
  MobilePullResponse,
  MobilePushRequest,
} from "@/types/sync";
import type {
  PatientPhotoCursor,
  PatientPhotoPage,
} from "@/helpers/sync/patientPhotoPages";

import {
  mapPullChanges,
  toPullPayload,
  toPushPayload,
  type WireMobilePullResponse,
} from "@/helpers/sync/sync";
import { httpClient } from "../httpClient";
import {
  PATIENT_PHOTO_PAGE_SIZE,
  SYNC_MOBILE_PATIENT_PHOTOS_PATH,
  SYNC_MOBILE_PULL_PATH,
  SYNC_MOBILE_PUSH_PATH,
} from "@/constants/sync";

type WirePatientPhotoPage = {
  photos?: { id?: string; profilePhoto?: string | null }[];
  hasMore?: boolean;
  nextPatientId?: string | null;
  updatedAfter?: number | null;
};

export async function pullChanges(
  request: MobilePullRequest,
): Promise<MobilePullResponse> {
  const response = await httpClient.post<WireMobilePullResponse>(
    SYNC_MOBILE_PULL_PATH,
    toPullPayload(request),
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
  await httpClient.post(SYNC_MOBILE_PUSH_PATH, toPushPayload(request));
}

export async function fetchPatientPhotoPage(
  customerId: string,
  cursor: PatientPhotoCursor | null,
): Promise<PatientPhotoPage> {
  const response = await httpClient.post<WirePatientPhotoPage>(
    SYNC_MOBILE_PATIENT_PHOTOS_PATH,
    {
      customer_id: customerId,
      limit: PATIENT_PHOTO_PAGE_SIZE,
      ...(cursor
        ? {
            updated_after: cursor.updatedAfter,
            after_patient_id: cursor.afterPatientId,
          }
        : {}),
    },
  );

  const photos = (response.data.photos ?? []).flatMap((photo) => {
    if (!photo.id) {
      return [];
    }

    return [
      {
        id: photo.id,
        profilePhoto: photo.profilePhoto ?? null,
      },
    ];
  });

  return {
    photos,
    hasMore: response.data.hasMore === true,
    nextPatientId: response.data.nextPatientId ?? null,
    updatedAfter:
      typeof response.data.updatedAfter === "number"
        ? response.data.updatedAfter
        : null,
  };
}
