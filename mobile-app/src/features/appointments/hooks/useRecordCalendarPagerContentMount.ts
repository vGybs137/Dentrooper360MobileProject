import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { calendarPerformancePagerMountTracker } from "../utils/calendarPerformancePagerMountTracker";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import type { CalendarPerformancePagerId } from "../utils/calendarPerformance.types";

/** Count actual page-content mounts and unmounts. */
export function useRecordCalendarPagerContentMount(
  pagerId: CalendarPerformancePagerId,
): void {
  const measurementActive = useCalendarPerformanceProbeStore((state) =>
    isCalendarPerformanceBaselineEnabled() ? state.measurementActive : false,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }

    calendarPerformancePagerMountTracker.increment(pagerId);
    return () => {
      calendarPerformancePagerMountTracker.decrement(pagerId);
    };
  }, [measurementActive, pagerId]);
}
