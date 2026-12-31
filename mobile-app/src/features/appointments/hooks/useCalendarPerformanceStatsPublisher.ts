import { useEffect } from "react";

import { CALENDAR_PERFORMANCE_STATS_PUBLISH_MS } from "../constants/calendarPerformance.constants";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { calendarPerformanceFrameAggregator } from "../utils/calendarPerformanceFrameAggregator";
import { calendarPerformancePagerMountTracker } from "../utils/calendarPerformancePagerMountTracker";
import { calendarPerformanceSubscriptionCounter } from "../utils/calendarPerformanceSubscriptionCounter";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";

/** Publish aggregated probe statistics at a low frequency. */
export function useCalendarPerformanceStatsPublisher(): void {
  const measurementActive = useCalendarPerformanceProbeStore(
    (state) => state.measurementActive,
  );
  const publishProbeStats = useCalendarPerformanceProbeStore(
    (state) => state.publishProbeStats,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }

    const publish = () => {
      const frames = calendarPerformanceFrameAggregator.read();
      publishProbeStats({
        jsFrameMaxGapMs: frames.maxGapMs,
        jsDroppedFrames: frames.droppedFrames,
        activeAppointmentSubscriptions:
          calendarPerformanceSubscriptionCounter.read(),
        actualMountedPages: calendarPerformancePagerMountTracker.read(),
      });
    };

    publish();
    const timer = setInterval(publish, CALENDAR_PERFORMANCE_STATS_PUBLISH_MS);
    return () => clearInterval(timer);
  }, [measurementActive, publishProbeStats]);
}
