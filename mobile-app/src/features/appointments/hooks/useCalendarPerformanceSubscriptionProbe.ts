import { useEffect } from "react";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { installCalendarPerformanceSubscriptionProbe } from "../utils/installCalendarPerformanceSubscriptionProbe";
import { calendarPerformanceSubscriptionCounter } from "../utils/calendarPerformanceSubscriptionCounter";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";

/** Keep the appointment observer counter installed for the measurement session. */
export function useCalendarPerformanceSubscriptionProbe(): void {
  const measurementActive = useCalendarPerformanceProbeStore(
    (state) => state.measurementActive,
  );

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled() || !measurementActive) {
      return;
    }

    installCalendarPerformanceSubscriptionProbe();
    return () => {
      calendarPerformanceSubscriptionCounter.reset();
    };
  }, [measurementActive]);
}
