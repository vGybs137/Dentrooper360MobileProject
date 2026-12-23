import { SYNC_TABLE_NAMES } from "./constants/sync.constants";
import type { MobilePullResponse, SyncTableChanges } from "./types";

function recordId(record: Record<string, unknown>): string | null {
  return typeof record.id === "string" ? record.id : null;
}

function hasCreated(changes: SyncTableChanges, id: string): boolean {
  return changes.created.some((record) => recordId(record) === id);
}

function hasRecord(changes: SyncTableChanges, id: string): boolean {
  return (
    hasCreated(changes, id) ||
    changes.updated.some((record) => recordId(record) === id)
  );
}

function emptyTableChanges(): SyncTableChanges {
  return { created: [], updated: [], deleted: [] };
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
