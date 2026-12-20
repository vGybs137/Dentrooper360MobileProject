import { CLINICAL_PULL_PAGE_SIZE, SYNC_TABLE_NAMES } from "@/core/sync/constants/sync";
import type {
  MobilePullRequest,
  MobilePullResponse,
  SyncTableChanges,
} from "@/core/sync/types";
import { ApiError } from "@/core/api/types";

const MAX_CLINICAL_PAGES = 10_000;

export function stripProfilePhotos(
  changes: MobilePullResponse["changes"],
): MobilePullResponse["changes"] {
  const patients = changes.patients;
  if (!patients) {
    return changes;
  }

  for (const record of [...patients.created, ...patients.updated]) {
    delete record.profile_photo;
  }

  return changes;
}

export function mergeSyncChanges(
  target: MobilePullResponse["changes"],
  incoming: MobilePullResponse["changes"],
): void {
  for (const table of SYNC_TABLE_NAMES) {
    const next = incoming[table];
    if (!next) {
      continue;
    }

    const current = target[table] ?? emptyTableChanges();
    target[table] = current;
    mergeTable(current, next);
  }
}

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

function mergeTable(current: SyncTableChanges, next: SyncTableChanges): void {
  for (const id of next.deleted) {
    if (!current.deleted.includes(id)) {
      current.deleted.push(id);
    }

    current.created = current.created.filter((record) => recordId(record) !== id);
    current.updated = current.updated.filter((record) => recordId(record) !== id);
  }

  for (const record of next.created) {
    const id = recordId(record);
    if (!id || current.deleted.includes(id) || hasRecord(current, id)) {
      continue;
    }

    current.created.push(record);
  }

  for (const record of next.updated) {
    const id = recordId(record);
    if (!id || current.deleted.includes(id) || hasCreated(current, id)) {
      continue;
    }

    const index = current.updated.findIndex((existing) => recordId(existing) === id);
    if (index >= 0) {
      current.updated[index] = record;
    } else {
      current.updated.push(record);
    }
  }
}

function hasRecord(changes: SyncTableChanges, id: string): boolean {
  return hasCreated(changes, id) || changes.updated.some((record) => recordId(record) === id);
}

function hasCreated(changes: SyncTableChanges, id: string): boolean {
  return changes.created.some((record) => recordId(record) === id);
}

function recordId(record: Record<string, unknown>): string | null {
  return typeof record.id === "string" ? record.id : null;
}

function emptyTableChanges(): SyncTableChanges {
  return { created: [], updated: [], deleted: [] };
}
