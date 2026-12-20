import type { ComponentProps } from "react";
import { View } from "react-native";
import Animated from "react-native-reanimated";

import { ThemedIcon, ThemedText, chevronDownIcon, semantic } from "@/design-system";

import { InitialsAvatar } from "./InitialsAvatar";

type SettingsProfileRowProps = {
  displayName: string;
  clinicLabel: string | null;
  initials: string;
  initialsColors: { background: string; foreground: string };
  /** Rotating chevron shown when the row toggles the clinic switcher. */
  chevronStyle?: ComponentProps<typeof Animated.View>["style"];
};

export function SettingsProfileRow({
  displayName,
  clinicLabel,
  initials,
  initialsColors,
  chevronStyle,
}: SettingsProfileRowProps) {
  return (
    <View
      style={{
        flexDirection: "row",
        alignItems: "center",
        gap: semantic.space.gap.default,
        paddingHorizontal: semantic.space.inline.comfortable,
        paddingVertical: semantic.space.stack.default,
      }}
    >
      <InitialsAvatar colors={initialsColors} initials={initials} />

      <View style={{ flex: 1, minWidth: 0, gap: semantic.space.gap.compact }}>
        <ThemedText className="font-semibold" numberOfLines={1} variant="body">
          {displayName}
        </ThemedText>
        {clinicLabel ? (
          <ThemedText numberOfLines={1} tone="muted" variant="label">
            {clinicLabel}
          </ThemedText>
        ) : null}
      </View>

      {chevronStyle ? (
        <Animated.View style={chevronStyle}>
          <ThemedIcon dimension={16} name={chevronDownIcon} tone="muted" />
        </Animated.View>
      ) : null}
    </View>
  );
}
