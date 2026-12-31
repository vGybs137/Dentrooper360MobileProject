import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import type { ScheduleViewMode } from "../state/scheduleViewModeStore";

/** Development-only keep-alive view counter. */
export function useRecordCalendarKeepAlive(
  mounted: Record<ScheduleViewMode, boolean>,
): void {
  useEffect(() => {
    if (!__DEV__) {
      return;
    }
    const keepAliveViews = (["month", "week", "day"] as ScheduleViewMode[]).filter(
      (mode) => mounted[mode],
    );
    useCalendarPerformanceProbeStore.getState().setKeepAliveViews(keepAliveViews);
  }, [mounted]);
}
