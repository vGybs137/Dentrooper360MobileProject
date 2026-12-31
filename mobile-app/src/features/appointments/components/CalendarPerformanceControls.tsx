import { Pressable, StyleSheet, Text, View } from "react-native";

import { useCalendarPerformanceFixtureActions } from "../hooks/useCalendarPerformanceFixtureActions";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import type { CalendarPerformanceDataset } from "../utils/calendarPerformance.types";

type CalendarPerformanceControlsProps = {
  onStatus: (status: string) => void;
};

const DATASETS: CalendarPerformanceDataset[] = ["sparse", "typical", "dense"];

/** Development-only fixture seed, clear, and probe reset controls. */
export function CalendarPerformanceControls({
  onStatus,
}: CalendarPerformanceControlsProps) {
  const { seedDataset, clearFixtures } = useCalendarPerformanceFixtureActions({
    onStatus,
  });
  const resetJsFrameStats = useCalendarPerformanceProbeStore(
    (state) => state.resetJsFrameStats,
  );

  return (
    <View style={styles.row}>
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
      <Pressable onPress={resetJsFrameStats} style={styles.button}>
        <Text style={styles.buttonLabel}>reset</Text>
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
