import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import type { CalendarPerformancePagerId } from "../utils/calendarPerformance.types";

/** Development-only pager mount counter. */
export function useRecordCalendarPagerMount(
  pagerId: CalendarPerformancePagerId,
  pageCount: number,
  pageIndex: number,
  radius: number,
): void {
  useEffect(() => {
    if (!__DEV__) {
      return;
    }
    let mountedContentPages = 0;
    for (let index = 0; index < pageCount; index += 1) {
      if (Math.abs(index - pageIndex) <= radius) {
        mountedContentPages += 1;
      }
    }
    useCalendarPerformanceProbeStore.getState().setPagerMount(pagerId, {
      pageCount,
      mountedContentPages,
      emptyPages: pageCount - mountedContentPages,
      pageIndex,
    });
  }, [pageCount, pageIndex, pagerId, radius]);
}
