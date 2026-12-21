import { type SharedValue, useAnimatedStyle } from "react-native-reanimated";

import { getSlideFromRightToLeftOffset } from "@/design-system";

export function useSlideFromRightToLeftStyle(
  enterProgress: SharedValue<number>,
  exitProgress: SharedValue<number>,
  width: number,
) {
  return useAnimatedStyle(() => ({
    transform: [
      {
        translateX: getSlideFromRightToLeftOffset(
          enterProgress.value,
          exitProgress.value,
          width,
        ),
      },
    ],
  }));
}
