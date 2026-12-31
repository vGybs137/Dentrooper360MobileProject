import { Pressable, StyleSheet, Text, View } from "react-native";

import { useCalendarPerformanceFixtureActions } from "../hooks/useCalendarPerformanceFixtureActions";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { calendarPerformanceFrameAggregator } from "../utils/calendarPerformanceFrameAggregator";
import type { CalendarPerformanceDataset } from "../utils/calendarPerformance.types";

type CalendarPerformanceControlsProps = {
  onStatus: (status: string) => void;
  onHide: () => void;
};

const DATASETS: CalendarPerformanceDataset[] = [
  "sparse",
  "typical",
  "dense",
  "overnight",
  "multiDay",
  "outOfHours",
  "dst",
  "largeHistory",
  "campaign",
];

/** Fixture seed, clear, isolate confirm, and overlay hide controls. */
export function CalendarPerformanceControls({
  onStatus,
  onHide,
}: CalendarPerformanceControlsProps) {
  const { seedDataset, clearFixtures } = useCalendarPerformanceFixtureActions({
    onStatus,
  });
  const isolatedClinicConfirmed = useCalendarPerformanceProbeStore(
    (state) => state.isolatedClinicConfirmed,
  );
  const setIsolatedClinicConfirmed = useCalendarPerformanceProbeStore(
    (state) => state.setIsolatedClinicConfirmed,
  );
  const resetJsFrameStats = useCalendarPerformanceProbeStore(
    (state) => state.resetJsFrameStats,
  );

  return (
    <View style={styles.row}>
      <Pressable
        onPress={() => setIsolatedClinicConfirmed(!isolatedClinicConfirmed)}
        style={styles.button}
      >
        <Text style={styles.buttonLabel}>
          {isolatedClinicConfirmed ? "isolated yes" : "confirm isolated"}
        </Text>
      </Pressable>
      {DATASETS.map((dataset) => (
        <Pressable
          key={dataset}
          onPress={() => {
            void seedDataset(dataset);
          }}
          style={styles.button}
        >
          <Text style={styles.buttonLabel}>{dataset}</Text>
        </Pressable>
      ))}
      <Pressable
        onPress={() => {
          void clearFixtures();
        }}
        style={styles.button}
      >
        <Text style={styles.buttonLabel}>clear</Text>
      </Pressable>
      <Pressable
        onPress={() => {
          calendarPerformanceFrameAggregator.reset();
          resetJsFrameStats();
        }}
        style={styles.button}
      >
        <Text style={styles.buttonLabel}>reset</Text>
      </Pressable>
      <Pressable onPress={onHide} style={styles.button}>
        <Text style={styles.buttonLabel}>hide</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: "row",
    flexWrap: "wrap",
    gap: 4,
    marginTop: 4,
  },
  button: {
    backgroundColor: "#1f4b99",
    paddingHorizontal: 6,
    paddingVertical: 3,
  },
  buttonLabel: {
    color: "#ffffff",
    fontSize: 10,
  },
});
