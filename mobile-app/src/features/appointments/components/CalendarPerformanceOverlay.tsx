import { useEffect, useState } from "react";
import { StyleSheet, View } from "react-native";

import { useCalendarPerformanceFrameProbe } from "../hooks/useCalendarPerformanceFrameProbe";
import { useCalendarPerformanceStatsPublisher } from "../hooks/useCalendarPerformanceStatsPublisher";
import { useCalendarPerformanceSubscriptionProbe } from "../hooks/useCalendarPerformanceSubscriptionProbe";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import { installCalendarPerformanceSubscriptionProbe } from "../utils/installCalendarPerformanceSubscriptionProbe";
import type { ScheduleViewMode } from "../state/scheduleViewModeStore";

import { CalendarPerformanceControls } from "./CalendarPerformanceControls";
import { CalendarPerformanceEnableChip } from "./CalendarPerformanceEnableChip";
import { CalendarPerformanceStats } from "./CalendarPerformanceStats";

if (isCalendarPerformanceBaselineEnabled()) {
  installCalendarPerformanceSubscriptionProbe();
}

type CalendarPerformanceOverlayProps = {
  viewMode: ScheduleViewMode;
};

/**
 * Measurement overlay. Hidden until the tester enables it, and hideable so
 * it does not intercept calendar gestures.
 */
export function CalendarPerformanceOverlay({
  viewMode,
}: CalendarPerformanceOverlayProps) {
  useCalendarPerformanceFrameProbe();
  useCalendarPerformanceStatsPublisher();
  useCalendarPerformanceSubscriptionProbe();

  const selectedDayKey = useCalendarSelectionStore(
    (state) => state.selectedDayKey,
  );
  const recordSelectedDayChange = useCalendarPerformanceProbeStore(
    (state) => state.recordSelectedDayChange,
  );
  const measurementActive = useCalendarPerformanceProbeStore(
    (state) => state.measurementActive,
  );
  const overlayVisible = useCalendarPerformanceProbeStore(
    (state) => state.overlayVisible,
  );
  const setMeasurementActive = useCalendarPerformanceProbeStore(
    (state) => state.setMeasurementActive,
  );
  const setOverlayVisible = useCalendarPerformanceProbeStore(
    (state) => state.setOverlayVisible,
  );
  const [status, setStatus] = useState("idle");

  useEffect(() => {
    if (!measurementActive) {
      return;
    }
    recordSelectedDayChange(selectedDayKey, Date.now());
  }, [measurementActive, recordSelectedDayChange, selectedDayKey]);

  if (!isCalendarPerformanceBaselineEnabled()) {
    return null;
  }

  if (!overlayVisible) {
    return (
      <CalendarPerformanceEnableChip
        onEnable={() => {
          setMeasurementActive(true);
          setOverlayVisible(true);
        }}
      />
    );
  }

  return (
    <View pointerEvents="box-none" style={styles.host}>
      <View style={styles.panel}>
        <CalendarPerformanceStats viewMode={viewMode} status={status} />
        <CalendarPerformanceControls
          onStatus={setStatus}
          onHide={() => setOverlayVisible(false)}
        />
      </View>
    </View>
  );
}

const styles = StyleSheet.create({
  host: {
    position: "absolute",
    top: 8,
    right: 8,
    zIndex: 20,
  },
  panel: {
    backgroundColor: "rgba(0,0,0,0.72)",
    padding: 6,
    maxWidth: 280,
  },
});
