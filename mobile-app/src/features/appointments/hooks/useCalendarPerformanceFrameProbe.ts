import { useEffect } from "react";

import { CALENDAR_PERFORMANCE_JS_FRAME_BUDGET_MS } from "../constants/calendarPerformance.constants";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";

/** Development-only JS frame-gap probe. No-ops when `__DEV__` is false. */
export function useCalendarPerformanceFrameProbe(): void {
  const recordJsFrameGap = useCalendarPerformanceProbeStore(
    (state) => state.recordJsFrameGap,
  );

  useEffect(() => {
    if (!__DEV__) {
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
      recordJsFrameGap(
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
  }, [recordJsFrameGap]);
}
