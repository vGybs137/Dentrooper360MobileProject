import { View } from "react-native";

import { DETAILS_HERO_CTA_ICON_SIZE } from "../layout.constants";

import { Button } from "./Button";
import { ThemedIcon, type ThemedIconProps } from "./ThemedIcon";
import { ThemedText } from "./ThemedText";

export type DetailsHeroCtaProps = {
  accessibilityLabel: string;
  disabled?: boolean;
  icon: NonNullable<ThemedIconProps["name"]>;
  label: string;
  onPress: () => void;
};

export function DetailsHeroCta({
  accessibilityLabel,
  disabled,
  icon,
  label,
  onPress,
}: DetailsHeroCtaProps) {
  return (
    <Button
      accessibilityLabel={accessibilityLabel}
      className="min-w-0 flex-1 items-center gap-1.5 py-1"
      disabled={disabled}
      hitSlop={6}
      onPress={onPress}
      size="none"
      style={({ pressed }) =>
        pressed && !disabled ? { opacity: 0.7 } : undefined
      }
      tone="neutral"
      variant="ghost"
    >
      <View
        className="items-center justify-center rounded-full bg-brand-subtle"
        style={{
          width: DETAILS_HERO_CTA_ICON_SIZE,
          height: DETAILS_HERO_CTA_ICON_SIZE,
        }}
      >
        <ThemedIcon
          dimension={22}
          name={icon}
          tone={disabled ? "muted" : "brand"}
        />
      </View>
      <ThemedText
        align="center"
        className="font-medium"
        numberOfLines={2}
        tone={disabled ? "muted" : "default"}
        variant="label"
      >
        {label}
      </ThemedText>
    </Button>
  );
}
