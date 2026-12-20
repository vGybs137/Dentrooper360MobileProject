import type { ComponentProps, ReactNode } from "react";
import { View } from "react-native";
import Animated from "react-native-reanimated";

import { semantic } from "@/design-system";

type ClinicSwitcherPanelProps = {
  expanded: boolean;
  containerStyle: ComponentProps<typeof Animated.View>["style"];
  children: ReactNode;
};

export function ClinicSwitcherPanel({
  expanded,
  containerStyle,
  children,
}: ClinicSwitcherPanelProps) {
  return (
    <Animated.View pointerEvents={expanded ? "auto" : "none"} style={containerStyle}>
      <View
        style={{
          paddingBottom: semantic.space.stack.compact,
          gap: semantic.space.gap.compact,
        }}
      >
        <View
          className="h-px bg-border-subtle"
          style={{
            marginHorizontal: semantic.space.inline.comfortable,
            marginBottom: semantic.space.stack.compact,
          }}
        />
        {children}
      </View>
    </Animated.View>
  );
}
