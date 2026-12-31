import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import type { CalendarPerformanceCacheSource } from "../utils/calendarPerformance.types";

/** Loaded cache-key counter. This is not the live subscription count. */
export function useRecordCalendarCacheKeys(
  source: CalendarPerformanceCacheSource,
  count: number,
): void {
  const measurementActive = useCalendarPerformanceProbeStore((state) =>
    isCalendarPerformanceBaselineEnabled() ? state.measurementActive : false,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }
    useCalendarPerformanceProbeStore.getState().setLoadedCacheKeys(source, count);
    return () => {
      useCalendarPerformanceProbeStore.getState().clearLoadedCacheKeys(source);
    };
  }, [count, measurementActive, source]);
}
