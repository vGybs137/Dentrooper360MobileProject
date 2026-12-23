import { type SharedValue, useAnimatedStyle } from "react-native-reanimated";

import { getSlideFromRightOffset } from "@/design-system";

export function useSlideFromRightStyle(
  progress: SharedValue<number>,
  width: number,
) {
  return useAnimatedStyle(() => ({
    transform: [{ translateX: getSlideFromRightOffset(progress.value, width) }],
  }));
}
