import type { Database } from "@nozbe/watermelondb";

import { httpClient } from "@/core/api";
import type { Patient } from "@/core/database";

import {
  PATIENT_PHOTO_PAGE_SIZE,
  SYNC_MOBILE_PATIENT_PHOTOS_PATH,
} from "./constants/sync.constants";

import type {
  PatientPhotoCursor,
  PatientPhotoPage,
  PatientPhotoRecord,
} from "./patientPhotoPages.types";
import { syncPatientPhotoPages } from "./syncPatientPhotoPages";

const PATIENT_PHOTO_CURSOR_KEY = "patient_photo_cursor";

type WirePatientPhotoPage = {
  photos?: { id?: string; profilePhoto?: string | null }[];
  hasMore?: boolean;
  nextPatientId?: string | null;
  updatedAfter?: number | null;
};

export async function syncPatientPhotos(
  database: Database,
  customerId: string,
): Promise<void> {
  await syncPatientPhotoPages({
    loadCursor: async () =>
      readCursor(await database.localStorage.get<unknown>(PATIENT_PHOTO_CURSOR_KEY)),
    saveCursor: (cursor) => database.localStorage.set(PATIENT_PHOTO_CURSOR_KEY, cursor),
    fetchPage: (cursor) => fetchPatientPhotoPage(customerId, cursor),
    apply: (photos) => applyPatientPhotoPage(database, photos),
  });
}

async function fetchPatientPhotoPage(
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
    { withProviderSession: true, summarizeLogBody: true },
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
      typeof response.data.updatedAfter === "number" ? response.data.updatedAfter : null,
  };
}

async function applyPatientPhotoPage(
  database: Database,
  photos: PatientPhotoRecord[],
): Promise<void> {
  if (photos.length === 0) {
    return;
  }

  const patients = database.get<Patient>("patients");
  const found: { patient: Patient; profilePhoto: string | null }[] = [];

  for (const photo of photos) {
    try {
      found.push({
        patient: await patients.find(photo.id),
        profilePhoto: photo.profilePhoto,
      });
    } catch {
      // The clinical pull has not created this patient yet.
    }
  }

  await database.write(async () => {
    const batch = [];

    for (const { patient, profilePhoto } of found) {
      if (patient.syncStatus !== "synced" || patient.profilePhoto === profilePhoto) {
        continue;
      }

      // Watermelon 0.28 has no prepareMarkAsSynced. Setting the column without
      // marking it changed leaves _status synced, so the next push does not upload the photo.
      // prepareUpdate must be passed to batch in the same synchronous turn.
      patient.prepareUpdate((record) => {
        record._dangerouslySetRawWithoutMarkingColumnChange(
          "profile_photo",
          profilePhoto,
        );
      });
      batch.push(patient);
    }

    if (batch.length > 0) {
      await database.batch(...batch);
    }
  });
}

function readCursor(value: unknown): PatientPhotoCursor | null {
  if (!value || typeof value !== "object") {
    return null;
  }

  const cursor = value as Partial<PatientPhotoCursor>;
  if (typeof cursor.updatedAfter !== "number" || typeof cursor.afterPatientId !== "string") {
    return null;
  }

  if (!cursor.afterPatientId) {
    return null;
  }

  return {
    updatedAfter: cursor.updatedAfter,
    afterPatientId: cursor.afterPatientId,
  };
}
