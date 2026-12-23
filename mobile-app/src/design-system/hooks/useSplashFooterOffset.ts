import { useSafeAreaInsets } from "react-native-safe-area-context";

import { semantic } from "../tokens";

export function useSplashFooterOffset() {
  const insets = useSafeAreaInsets();

  return (
    semantic.type.label.lineHeight * 2 +
    semantic.space.gap.compact +
    semantic.space.page +
    insets.bottom
  );
}
