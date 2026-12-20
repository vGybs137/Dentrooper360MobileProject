import type { ReactNode } from "react";
import { View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { BrandLogo } from "./BrandLogo";
import { SplashAttribution } from "./SplashAttribution";
import { ThemedView } from "./ThemedView";
import { semantic } from "../tokens";

export function BrandedSplash({ children }: { children?: ReactNode }) {
  const insets = useSafeAreaInsets();

  return (
    <ThemedView surface="default" style={{ flex: 1 }}>
      <View
        style={{
          flex: 1,
          alignItems: "center",
          justifyContent: "center",
        }}
      >
        <BrandLogo />
      </View>
      <View
        pointerEvents="box-none"
        style={{
          position: "absolute",
          right: 0,
          bottom: 0,
          left: 0,
          alignItems: "center",
          paddingHorizontal: semantic.space.inline.comfortable,
          paddingBottom: semantic.space.page + insets.bottom,
          gap: semantic.space.gap.default,
        }}
      >
        {children}
        <SplashAttribution />
      </View>
    </ThemedView>
  );
}
