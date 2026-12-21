import { type SharedValue, useAnimatedStyle } from "react-native-reanimated";

import { loginLogoRestY } from "../utils/loginLogoRestState";

export function useLoginLogoIntroStyle(
  enabled: boolean,
  windowHeight: number,
  progress: SharedValue<number>,
  logoHeight: SharedValue<number>,
) {
  return useAnimatedStyle(() => {
    if (!enabled || logoHeight.value === 0) {
      return { transform: [{ translateY: 0 }] };
    }

    const centeredTop = (windowHeight - logoHeight.value) / 2;
    const offset = Math.max(centeredTop - loginLogoRestY.value, 0);

    return {
      transform: [{ translateY: (1 - progress.value) * offset }],
    };
  });
}
