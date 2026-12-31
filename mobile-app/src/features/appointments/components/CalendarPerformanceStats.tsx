import { StyleSheet, Text } from "react-native";

import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import type { ScheduleViewMode } from "../state/scheduleViewModeStore";

type CalendarPerformanceStatsProps = {
  viewMode: ScheduleViewMode;
  status: string;
};

/** Development-only readout of calendar probe counters. */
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
        pages m{pagerMounts.month?.mountedContentPages ?? "-"}/
        {pagerMounts.month?.pageCount ?? "-"} w
        {pagerMounts.week?.mountedContentPages ?? "-"}/
        {pagerMounts.week?.pageCount ?? "-"} d
        {pagerMounts.day?.mountedContentPages ?? "-"}/
        {pagerMounts.day?.pageCount ?? "-"}
      </Text>
      <Text style={styles.line}>
        cache m{loadedCacheKeys.month ?? "-"} w{loadedCacheKeys.week ?? "-"} d
        {loadedCacheKeys.day ?? "-"}
      </Text>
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
