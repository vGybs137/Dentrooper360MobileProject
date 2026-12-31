import { StyleSheet, Text } from "react-native";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import type { ScheduleViewMode } from "../state/scheduleViewModeStore";

type CalendarPerformanceStatsProps = {
  viewMode: ScheduleViewMode;
  status: string;
};

/** Readout of calendar probe counters. */
export function CalendarPerformanceStats({
  viewMode,
  status,
}: CalendarPerformanceStatsProps) {
  const selectedDayKey = useCalendarSelectionStore(
    (state) => state.selectedDayKey,
  );
  const keepAliveViews = useCalendarPerformanceProbeStore(
    (state) => state.keepAliveViews,
  );
  const pagerMounts = useCalendarPerformanceProbeStore(
    (state) => state.pagerMounts,
  );
  const loadedCacheKeys = useCalendarPerformanceProbeStore(
    (state) => state.loadedCacheKeys,
  );
  const activeAppointmentSubscriptions = useCalendarPerformanceProbeStore(
    (state) => state.activeAppointmentSubscriptions,
  );
  const jsFrameMaxGapMs = useCalendarPerformanceProbeStore(
    (state) => state.jsFrameMaxGapMs,
  );
  const jsDroppedFrames = useCalendarPerformanceProbeStore(
    (state) => state.jsDroppedFrames,
  );

  return (
    <>
      <Text style={styles.line}>CAL-T-003 {viewMode}</Text>
      <Text style={styles.line}>day {selectedDayKey}</Text>
      <Text style={styles.line}>alive {keepAliveViews.join(",") || "-"}</Text>
      <Text style={styles.line}>
        calc m{pagerMounts.month?.calculatedMountedPages ?? "-"} w
        {pagerMounts.week?.calculatedMountedPages ?? "-"} d
        {pagerMounts.day?.calculatedMountedPages ?? "-"}
      </Text>
      <Text style={styles.line}>
        mount m{pagerMounts.month?.actualMountedPages ?? "-"} w
        {pagerMounts.week?.actualMountedPages ?? "-"} d
        {pagerMounts.day?.actualMountedPages ?? "-"}
      </Text>
      <Text style={styles.line}>
        cache m{loadedCacheKeys.month ?? "-"} w{loadedCacheKeys.week ?? "-"} d
        {loadedCacheKeys.day ?? "-"}
      </Text>
      <Text style={styles.line}>subs {activeAppointmentSubscriptions}</Text>
      <Text style={styles.line}>
        js gap {jsFrameMaxGapMs.toFixed(1)} drop {jsDroppedFrames}
      </Text>
      <Text style={styles.line}>{status}</Text>
    </>
  );
}

const styles = StyleSheet.create({
  line: {
    color: "#ffffff",
    fontSize: 10,
  },
});
