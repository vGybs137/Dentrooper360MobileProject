import { View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { SplashAttribution } from "./SplashAttribution";
import { semantic } from "../tokens";

export function SplashFooter() {
  const insets = useSafeAreaInsets();

  return (
    <View
      className="absolute inset-x-0 bottom-0 items-center"
      pointerEvents="none"
      style={{ paddingBottom: semantic.space.page + insets.bottom }}
    >
      <SplashAttribution />
    </View>
  );
}
