import type { ComponentProps, ReactNode } from "react";
import { View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import { Button, ThemedIcon, ThemedText, semantic } from "@/design-system";

const CHEVRON_SIZE = 35;

type AppointmentPatientHeroProps = {
  displayName: string;
  /** Rendered above the name when a patient is linked. */
  avatar: ReactNode;
  forwardIcon: ComponentProps<typeof ThemedIcon>["name"];
  onPress?: () => void;
};

export function AppointmentPatientHero({
  displayName,
  avatar,
  forwardIcon,
  onPress,
}: AppointmentPatientHeroProps) {
  const insets = useSafeAreaInsets();

  const content = (
    <View
      className="w-full items-center gap-stack bg-surface-sunken"
      style={{
        borderBottomLeftRadius: semantic.radius.dialog,
        borderBottomRightRadius: semantic.radius.dialog,
        paddingTop: insets.top + semantic.space.section,
        paddingBottom: semantic.space.section,
        paddingHorizontal: semantic.space.inline.default,
      }}
    >
      {avatar}

      <View className="w-full flex-row items-center">
        {onPress ? <View style={{ width: CHEVRON_SIZE }} /> : null}

        <ThemedText
          align="center"
          className="min-w-0 flex-1 font-semibold"
          numberOfLines={2}
          variant="title"
        >
          {displayName}
        </ThemedText>

        {onPress ? (
          <ThemedIcon dimension={CHEVRON_SIZE} name={forwardIcon} tone="muted" />
        ) : null}
      </View>
    </View>
  );

  if (!onPress) {
    return content;
  }

  return (
    <Button
      accessibilityLabel={displayName}
      onPress={onPress}
      size="none"
      style={({ pressed }) => (pressed ? { opacity: 0.92 } : undefined)}
      tone="neutral"
      variant="ghost"
    >
      {content}
    </Button>
  );
}
