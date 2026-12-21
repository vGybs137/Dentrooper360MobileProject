import { PHOTO_SYNC_BUDGET_MS } from "./constants/sync.constants";
import type { PatientPhotoPageSync } from "./patientPhotoPages.types";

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
