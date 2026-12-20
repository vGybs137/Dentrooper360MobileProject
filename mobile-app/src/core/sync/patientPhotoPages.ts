import { PHOTO_SYNC_BUDGET_MS } from "@/core/sync/constants/sync";

export type PatientPhotoRecord = {
  id: string;
  profilePhoto: string | null;
};

export type PatientPhotoPage = {
  photos: PatientPhotoRecord[];
  hasMore: boolean;
  nextPatientId: string | null;
  updatedAfter: number | null;
};

export type PatientPhotoCursor = {
  updatedAfter: number;
  afterPatientId: string;
};

export type PatientPhotoPageSync = {
  loadCursor: () => Promise<PatientPhotoCursor | null>;
  saveCursor: (cursor: PatientPhotoCursor) => Promise<void>;
  fetchPage: (cursor: PatientPhotoCursor | null) => Promise<PatientPhotoPage>;
  apply: (photos: PatientPhotoRecord[]) => Promise<void>;
  now?: () => number;
  budgetMs?: number;
};

/**
 * Pulls photo pages until the time budget runs out or the cursor is finished.
 * The cursor is stored after each successful page, so a later timeout resumes there.
 */
export async function syncPatientPhotoPages(
  sync: PatientPhotoPageSync,
): Promise<void> {
  const now = sync.now ?? Date.now;
  const budgetMs = sync.budgetMs ?? PHOTO_SYNC_BUDGET_MS;
  const started = now();
  let cursor = await sync.loadCursor();

  while (now() - started < budgetMs) {
    const page = await sync.fetchPage(cursor);
    await sync.apply(page.photos);

    if (page.updatedAfter != null && page.nextPatientId) {
      cursor = {
        updatedAfter: page.updatedAfter,
        afterPatientId: page.nextPatientId,
      };
      await sync.saveCursor(cursor);
    }

    if (!page.hasMore || !page.nextPatientId) {
      return;
    }
  }
}

/**
 * Photo transfer is separate from the clinical pull. A timeout here must not
 * make the clinic sync retry the change set that already succeeded.
 */
export async function backfillPhotosWithoutFailingSync(
  backfill: () => Promise<void>,
): Promise<void> {
  try {
    await backfill();
  } catch (error) {
    console.error("[ClinicSync] Profile photo backfill stopped", error);
  }
}
