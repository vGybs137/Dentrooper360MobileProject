import { useEffect, useState } from "react";
import { StyleSheet, View } from "react-native";

import { useCalendarPerformanceFrameProbe } from "../hooks/useCalendarPerformanceFrameProbe";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import type { ScheduleViewMode } from "../state/scheduleViewModeStore";

import { CalendarPerformanceControls } from "./CalendarPerformanceControls";
import { CalendarPerformanceStats } from "./CalendarPerformanceStats";

type CalendarPerformanceOverlayProps = {
  viewMode: ScheduleViewMode;
};

/** Development-only calendar measurement overlay. Not mounted in production. */
export function CalendarPerformanceOverlay({
  viewMode,
}: CalendarPerformanceOverlayProps) {
  useCalendarPerformanceFrameProbe();
  const selectedDayKey = useCalendarSelectionStore(
    (state) => state.selectedDayKey,
  );
  const recordSelectedDayChange = useCalendarPerformanceProbeStore(
    (state) => state.recordSelectedDayChange,
  );
  const [status, setStatus] = useState("idle");

  useEffect(() => {
    recordSelectedDayChange(selectedDayKey, Date.now());
  }, [recordSelectedDayChange, selectedDayKey]);

  if (!__DEV__) {
    return null;
  }

  return (
    <View pointerEvents="box-none" style={styles.host}>
      <View style={styles.panel}>
        <CalendarPerformanceStats viewMode={viewMode} status={status} />
        <CalendarPerformanceControls onStatus={setStatus} />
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
    maxWidth: 260,
  },
});
