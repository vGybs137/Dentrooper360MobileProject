import { useEffect } from "react";

import { CALENDAR_PERFORMANCE_JS_FRAME_BUDGET_MS } from "../constants/calendarPerformance.constants";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { calendarPerformanceFrameAggregator } from "../utils/calendarPerformanceFrameAggregator";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";

/** JS frame-gap probe. Aggregates outside React; does not publish per frame. */
export function useCalendarPerformanceFrameProbe(): void {
  const measurementActive = useCalendarPerformanceProbeStore(
    (state) => state.measurementActive,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }

    let frameId = 0;
    let lastMs = performance.now();
    let active = true;

    const onFrame = (nowMs: number) => {
      if (!active) {
        return;
      }
      const gapMs = nowMs - lastMs;
      lastMs = nowMs;
      calendarPerformanceFrameAggregator.record(
        gapMs,
        gapMs > CALENDAR_PERFORMANCE_JS_FRAME_BUDGET_MS * 1.5,
      );
      frameId = requestAnimationFrame(onFrame);
    };

    frameId = requestAnimationFrame(onFrame);
    return () => {
      active = false;
      cancelAnimationFrame(frameId);
    };
  }, [measurementActive]);
}
