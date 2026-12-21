import { useMemo } from "react";
import {
  useSafeAreaInsets,
  type EdgeInsets,
} from "react-native-safe-area-context";

import { stableSafeAreaInsets } from "../utils/stableSafeAreaInsets";

export function useStableSafeAreaInsets(): EdgeInsets {
  const { bottom, left, right, top } = useSafeAreaInsets();
  return useMemo(
    () => stableSafeAreaInsets({ bottom, left, right, top }),
    [bottom, left, right, top],
  );
}
