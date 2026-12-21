import type { QueryClient } from "@tanstack/react-query";

import { loadClinicRegistry } from "@/core/database";
import { useAuthStore } from "@/core/security";
import { sameCustomerId } from "@/shared";

import { removeClinic } from "./removeClinic";

/**
 * Finishes clinic wipes that were interrupted after the pending flag was set.
 * Inactive rows run first so an active-clinic handoff does not restore one of them.
 */
export async function resumePendingClinicRemovals(
  options: {
    queryClient?: QueryClient;
  } = {},
): Promise<void> {
  const registry = await loadClinicRegistry();
  const activeCustomerId = useAuthStore.getState().customerId;
  const pending = Object.values(registry.clinics)
    .filter((entry) => entry.pendingRemoval === true)
    .sort((a, b) => {
      const aActive = sameCustomerId(a.customerId, activeCustomerId) ? 1 : 0;
      const bActive = sameCustomerId(b.customerId, activeCustomerId) ? 1 : 0;
      return aActive - bActive;
    });

  for (const entry of pending) {
    try {
      await removeClinic(entry.customerId, options);
    } catch {
      // Leave pendingRemoval set so the next launch retries.
    }
  }
}
