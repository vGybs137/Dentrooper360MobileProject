import { useAuthStore } from "@/core/security";

import { useSchedulePreferencesStore } from "../state/schedulePreferencesStore";
import { prefetchScheduleAppointments } from "./prefetchScheduleAppointments";

/** Don't block splash if preferences persist is slow. */
const PREFS_HYDRATE_TIMEOUT_MS = 400;

function waitForSchedulePreferencesHydrated(): Promise<void> {
  if (useSchedulePreferencesStore.getState().hasHydrated) {
    return Promise.resolve();
  }

  return new Promise((resolve) => {
    let unsubscribe = () => {};
    const timeout = setTimeout(() => {
      unsubscribe();
      resolve();
    }, PREFS_HYDRATE_TIMEOUT_MS);

    unsubscribe = useSchedulePreferencesStore.subscribe((state) => {
      if (!state.hasHydrated) return;
      clearTimeout(timeout);
      unsubscribe();
      resolve();
    });
  });
}

/** Prefetch the signed-in provider's visible schedule windows, if any. */
export async function prepareScheduleAppointments(): Promise<void> {
  const providerId = useAuthStore.getState().user?.id;
  if (!providerId) return;
  await waitForSchedulePreferencesHydrated();
  try {
    await prefetchScheduleAppointments(providerId);
  } catch {
    // Calendar observers still load after mount if the snapshot fails.
  }
}
