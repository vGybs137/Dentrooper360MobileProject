import { useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";
import { useEffect, useState } from "react";

import { flushPendingClinicSqliteDeletes } from "@/core/database";
import {
  reconcilePairedClinicBinding,
  resumePendingClinicRemovals,
  resumePendingProviderLogout,
  retryPendingProviderRevocations,
} from "@/core/session";

import { clearForcedApplicationData } from "./clearForcedApplicationData";

/**
 * Finishes work interrupted by the previous run (SQLite deletes, provider logout,
 * clinic removals) and reconciles the paired clinic. Returns true when done.
 */
export function useStartupRecovery(
  hasHydrated: boolean,
  syncStatusHydrated: boolean,
): boolean {
  const router = useRouter();
  const queryClient = useQueryClient();
  const ready = hasHydrated && syncStatusHydrated;
  const [prevReady, setPrevReady] = useState(ready);
  const [pairingReconciled, setPairingReconciled] = useState(false);
  if (prevReady !== ready) {
    setPrevReady(ready);
    setPairingReconciled(false);
  }

  useEffect(() => {
    let cancelled = false;

    if (!ready) {
      return () => {
        cancelled = true;
      };
    }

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
        await resumePendingProviderLogout();
      } catch {
        // The marker stays set so the next launch deletes the provider session.
      }

      try {
        await retryPendingProviderRevocations();
      } catch {
        // The pending revocation record stays for a later online launch.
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
  }, [queryClient, ready, router]);

  return ready && pairingReconciled;
}
