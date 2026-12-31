import { Pressable, StyleSheet, Text, View } from "react-native";

type CalendarPerformanceEnableChipProps = {
  onEnable: () => void;
};

/** Explicit overlay enable control. Hidden after the tester opens the panel. */
export function CalendarPerformanceEnableChip({
  onEnable,
}: CalendarPerformanceEnableChipProps) {
  return (
    <View pointerEvents="box-none" style={styles.host}>
      <Pressable onPress={onEnable} style={styles.enable}>
        <Text style={styles.enableLabel}>CAL-T-003</Text>
      </Pressable>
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
  enable: {
    backgroundColor: "rgba(0,0,0,0.55)",
    paddingHorizontal: 6,
    paddingVertical: 3,
  },
  enableLabel: {
    color: "#ffffff",
    fontSize: 10,
  },
});
