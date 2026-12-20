import { useMemo } from "react";
import {
  useSafeAreaInsets,
  type EdgeInsets,
} from "react-native-safe-area-context";

import { stableSafeAreaInsets } from "../utils/stableSafeAreaInsets";

export function useStableSafeAreaInsets(): EdgeInsets {
  const insets = useSafeAreaInsets();
  return useMemo(
    () => stableSafeAreaInsets(insets),
    [insets.bottom, insets.left, insets.right, insets.top],
  );
}
