import { useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";
import { useEffect, useState } from "react";

import { flushPendingClinicSqliteDeletes } from "@/core/database";
import {
  reconcilePairedClinicBinding,
  resumePendingClinicRemovals,
  resumePendingDeviceLogout,
} from "@/core/session";

import { clearForcedApplicationData } from "./clearForcedApplicationData";

/**
 * Finishes work interrupted by the previous run (SQLite deletes, device logout,
 * clinic removals) and reconciles the paired clinic. Returns true when done.
 */
export function useStartupRecovery(
  hasHydrated: boolean,
  syncStatusHydrated: boolean,
): boolean {
  const router = useRouter();
  const queryClient = useQueryClient();
  const [pairingReconciled, setPairingReconciled] = useState(false);

  useEffect(() => {
    let cancelled = false;

    if (!hasHydrated || !syncStatusHydrated) {
      return () => {
        cancelled = true;
      };
    }

    setPairingReconciled(false);
    void (async () => {
      await flushPendingClinicSqliteDeletes();

      if (await clearForcedApplicationData()) {
        if (!cancelled) {
          setPairingReconciled(true);
          router.replace("/(auth)/onboarding" as Href);
        }
        return;
      }

      try {
        await resumePendingDeviceLogout();
      } catch {
        // The marker stays set so the next launch deletes any remaining tokens.
      }

      await resumePendingClinicRemovals({ queryClient });
      await reconcilePairedClinicBinding();
      if (!cancelled) {
        setPairingReconciled(true);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [hasHydrated, queryClient, syncStatusHydrated, router]);

  return pairingReconciled;
}
