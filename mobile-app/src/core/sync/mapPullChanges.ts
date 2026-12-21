import { SYNC_TABLE_NAMES } from "./constants/sync.constants";
import type { MobilePullResponse, SyncTableChanges } from "./types";
import type {
  WireMobilePullResponse,
  WireSyncTableChanges,
} from "./wireSync.types";

function mapTableChanges(changes?: WireSyncTableChanges): SyncTableChanges {
  return {
    created: changes?.created ?? [],
    updated: changes?.updated ?? [],
    deleted: changes?.deleted ?? [],
  };
}

export function mapPullChanges(
  changes: WireMobilePullResponse["changes"],
): MobilePullResponse["changes"] {
  const mapped: MobilePullResponse["changes"] = {};

  for (const table of SYNC_TABLE_NAMES) {
    mapped[table] = mapTableChanges(changes?.[table]);
  }

  return mapped;
}
