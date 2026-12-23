import type { SyncTableName } from "./types";

export type WireSyncTableChanges = {
  created?: Record<string, unknown>[];
  updated?: Record<string, unknown>[];
  deleted?: string[];
};

export type WireMobilePullResponse = {
  timestamp: number;
  changes?: Partial<Record<SyncTableName, WireSyncTableChanges>>;
  appliedSyncScope?: string | null;
  scopeVersion?: number | null;
  hasMore?: boolean;
  nextPatientId?: string | null;
};
