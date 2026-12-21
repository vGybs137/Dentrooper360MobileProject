import { useAuthStore } from "@/core/security";

import { canSyncOnCurrentNetwork } from "./canSyncOnCurrentNetwork";
import { SYNC_AFTER_WRITE_DEBOUNCE_MS } from "./constants/sync.constants";
import { useSyncStatusStore } from "./state/syncStatusStore";
import { synchronize } from "./synchronize";

let debounceTimer: ReturnType<typeof setTimeout> | null = null;
let pendingCustomerId: string | null = null;

async function flushRequestSync(customerId: string): Promise<void> {
  if (useAuthStore.getState().customerId !== customerId) {
    return;
  }

  const syncStatus = useSyncStatusStore.getState();
  if (syncStatus.isOfflineMode) {
    return;
  }

  const { allowed } = await canSyncOnCurrentNetwork(syncStatus.syncWifiOnly);
  if (!allowed) {
    return;
  }

  try {
    await synchronize(customerId);
  } catch {
    // Periodic sync and reconnect will retry.
  }
}

/** Drop a debounced sync so it cannot run after logout or a local wipe. */
export function cancelRequestSync(): void {
  if (debounceTimer) {
    clearTimeout(debounceTimer);
    debounceTimer = null;
  }

  pendingCustomerId = null;
}

/**
 * Schedules a background sync after local writes.
 * Debounced; no-op when offline or unpaired. Safe to fire-and-forget.
 */
export function requestSync(customerId?: string | null): void {
  const id = customerId ?? useAuthStore.getState().customerId;
  if (!id) {
    return;
  }

  pendingCustomerId = id;

  if (debounceTimer) {
    clearTimeout(debounceTimer);
  }

  debounceTimer = setTimeout(() => {
    debounceTimer = null;
    const target = pendingCustomerId;
    pendingCustomerId = null;
    if (!target) {
      return;
    }

    void flushRequestSync(target);
  }, SYNC_AFTER_WRITE_DEBOUNCE_MS);
}
