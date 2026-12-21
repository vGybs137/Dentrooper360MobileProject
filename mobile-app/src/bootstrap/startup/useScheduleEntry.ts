import { type Href, useRouter } from "expo-router";
import { useCallback, useRef, useState } from "react";

import { clinicDatabaseManager } from "@/core/database";
import { lockApp, useAppLockStore } from "@/core/security";
import { setOfflineMode } from "@/core/sync";

import { hideNativeSplash } from "./hideNativeSplash";
import { prepareScheduleEntry } from "./prepareScheduleEntry";

/** Opens the active clinic and replaces startup with the schedule tab, at most once. */
export function useScheduleEntry(customerId: string | null) {
  const router = useRouter();
  const isEnteringRef = useRef(false);
  const [isEntering, setIsEntering] = useState(false);

  const enterSchedule = useCallback(
    async (offline: boolean) => {
      const lock = useAppLockStore.getState();
      if (
        lock.enabled &&
        !lock.passwordFallback &&
        (lock.lastUnlockedAt == null || lock.isLocked)
      ) {
        lockApp();
        return;
      }

      if (isEnteringRef.current) {
        return;
      }

      isEnteringRef.current = true;
      setIsEntering(true);

      try {
        setOfflineMode(offline);
        if (customerId) {
          await clinicDatabaseManager.ensureActive(customerId);
        }
        await prepareScheduleEntry();
        void hideNativeSplash();
        router.replace("/(tabs)/schedule" as Href);
      } catch {
        isEnteringRef.current = false;
        setIsEntering(false);
      }
    },
    [customerId, router],
  );

  return { enterSchedule, isEntering };
}
