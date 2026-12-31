import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import type { ScheduleViewMode } from "../state/scheduleViewModeStore";

/** Keep-alive view counter with unmount cleanup. */
export function useRecordCalendarKeepAlive(
  mounted: Record<ScheduleViewMode, boolean>,
): void {
  const measurementActive = useCalendarPerformanceProbeStore((state) =>
    isCalendarPerformanceBaselineEnabled() ? state.measurementActive : false,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }
    const keepAliveViews = (["month", "week", "day"] as ScheduleViewMode[]).filter(
      (mode) => mounted[mode],
    );
    useCalendarPerformanceProbeStore.getState().setKeepAliveViews(keepAliveViews);
    return () => {
      useCalendarPerformanceProbeStore.getState().setKeepAliveViews([]);
    };
  }, [measurementActive, mounted]);
}
