import { Platform } from "react-native";

/** Shared virtualization defaults for entity lists of hundreds to thousands of rows. */
export const entityListPerformanceProps = {
  initialNumToRender: 12,
  maxToRenderPerBatch: 8,
  windowSize: 7,
  removeClippedSubviews: Platform.OS === "android",
} as const;
