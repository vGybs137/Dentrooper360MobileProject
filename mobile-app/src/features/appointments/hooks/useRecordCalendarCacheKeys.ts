import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import type { CalendarPerformanceCacheSource } from "../utils/calendarPerformance.types";

/** Development-only loaded cache-key counter. */
export function useRecordCalendarCacheKeys(
  source: CalendarPerformanceCacheSource,
  count: number,
): void {
  useEffect(() => {
    if (!__DEV__) {
      return;
    }
    useCalendarPerformanceProbeStore.getState().setLoadedCacheKeys(source, count);
  }, [count, source]);
}
