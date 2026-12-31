import { useEffect } from "react";
import { useDatabase } from "@nozbe/watermelondb/react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { calendarPerformanceSubscriptionProbe } from "../utils/calendarPerformanceSubscriptionProbe";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";

/** Count appointment observers only for an active measurement session. */
export function useCalendarPerformanceSubscriptionProbe(): void {
  const database = useDatabase();
  const measurementActive = useCalendarPerformanceProbeStore(
    (state) => state.measurementActive,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }

    calendarPerformanceSubscriptionProbe.install(database);
    return () => {
      calendarPerformanceSubscriptionProbe.uninstall();
    };
  }, [database, measurementActive]);
}
