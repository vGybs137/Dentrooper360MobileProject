import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { calendarPerformancePagerMountTracker } from "../utils/calendarPerformancePagerMountTracker";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import type { CalendarPerformancePagerId } from "../utils/calendarPerformance.types";

/** Record calculated pager radius separately from actual content mounts. */
export function useRecordCalendarPagerMount(
  pagerId: CalendarPerformancePagerId,
  pageCount: number,
  pageIndex: number,
  radius: number,
): void {
  const measurementActive = useCalendarPerformanceProbeStore((state) =>
    isCalendarPerformanceBaselineEnabled() ? state.measurementActive : false,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }

    let calculatedMountedPages = 0;
    for (let index = 0; index < pageCount; index += 1) {
      if (Math.abs(index - pageIndex) <= radius) {
        calculatedMountedPages += 1;
      }
    }

    useCalendarPerformanceProbeStore.getState().setPagerMount(pagerId, {
      pageCount,
      calculatedMountedPages,
      actualMountedPages:
        calendarPerformancePagerMountTracker.read()[pagerId] ?? 0,
      emptyPages: pageCount - calculatedMountedPages,
      pageIndex,
    });

    return () => {
      useCalendarPerformanceProbeStore.getState().clearPagerMount(pagerId);
    };
  }, [measurementActive, pageCount, pageIndex, pagerId, radius]);
}
