import { memo, useMemo } from "react";
import { useTranslation } from "react-i18next";
import { ScrollView, View } from "react-native";
import type { SharedValue } from "react-native-reanimated";

import {
  Button,
  ColorSwatch,
  EntitySearchBackButton,
  ThemedIcon,
  ThemedText,
  closeIcon,
  semantic,
} from "@/design-system";
import type { AppointmentSearchTypeOption } from "../../hooks/useAppointmentSearch";

export type AppointmentSearchBackButtonProps = {
  scrollY: SharedValue<number>;
  initialTop: number;
  pinnedTop: number;
  collapseScrollDistance: number;
  safeAreaTop: number;
  safeAreaLeft: number;
  safeAreaRight: number;
  selectedTypes: readonly AppointmentSearchTypeOption[];
  timeWindowLabel: string | null;
  onPress: () => void;
  onClearType: (typeId: string) => void;
  onClearTimeWindow: () => void;
};

function AppointmentSearchBackButtonComponent({
  scrollY,
  initialTop,
  pinnedTop,
  collapseScrollDistance,
  safeAreaTop,
  safeAreaLeft,
  safeAreaRight,
  selectedTypes,
  timeWindowLabel,
  onPress,
  onClearType,
  onClearTimeWindow,
}: AppointmentSearchBackButtonProps) {
  const { t } = useTranslation("a11y");
  const hasFilterChips = selectedTypes.length > 0 || timeWindowLabel != null;

  const clearHitStyle = useMemo(
    () => ({
      width: semantic.size["icon-sm"] + semantic.space.stack.compact,
      height: semantic.size["control-sm"],
      alignItems: "center" as const,
      justifyContent: "center" as const,
    }),
    [],
  );

  return (
    <EntitySearchBackButton
      collapseScrollDistance={collapseScrollDistance}
      initialTop={initialTop}
      onPress={onPress}
      pinnedTop={pinnedTop}
      safeAreaLeft={safeAreaLeft}
      safeAreaRight={safeAreaRight}
      safeAreaTop={safeAreaTop}
      scrollY={scrollY}
    >
      {hasFilterChips ? (
        <ScrollView
          horizontal
          showsHorizontalScrollIndicator={false}
          keyboardShouldPersistTaps="handled"
          contentContainerStyle={{
            alignItems: "center",
            justifyContent: "flex-end",
            gap: semantic.space.gap.compact,
            flexGrow: 1,
          }}
          style={{ flex: 1, marginStart: semantic.space.gap.default }}
        >
          {timeWindowLabel ? (
            <View className="h-control-sm max-w-[160px] flex-row items-center gap-gap-compact rounded-pill border-subtle border-foreground-default bg-surface-sunken ps-inline-compact pe-stack-compact">
              <ThemedText numberOfLines={1} variant="label">
                {timeWindowLabel}
              </ThemedText>
              <Button
                accessibilityLabel={t("clearFilter", {
                  label: timeWindowLabel,
                })}
                hitSlop={8}
                onPress={onClearTimeWindow}
                ripple={false}
                size="none"
                style={clearHitStyle}
                tone="neutral"
                variant="ghost"
              >
                <ThemedIcon
                  dimension={12}
                  name={closeIcon}
                  tone="muted"
                />
              </Button>
            </View>
          ) : null}
          {selectedTypes.map((type) => (
            <View
              className="h-control-sm max-w-[160px] flex-row items-center gap-gap-compact rounded-pill border-subtle border-foreground-default bg-surface-sunken ps-inline-compact pe-stack-compact"
              key={type.id}
            >
              {type.color ? (
                <ColorSwatch color={type.color} size={8} />
              ) : null}
              <ThemedText numberOfLines={1} variant="label">
                {type.name}
              </ThemedText>
              <Button
                accessibilityLabel={t("clearFilter", { label: type.name })}
                hitSlop={8}
                onPress={() => onClearType(type.id)}
                ripple={false}
                size="none"
                style={clearHitStyle}
                tone="neutral"
                variant="ghost"
              >
                <ThemedIcon
                  dimension={12}
                  name={closeIcon}
                  tone="muted"
                />
              </Button>
            </View>
          ))}
        </ScrollView>
      ) : null}
    </EntitySearchBackButton>
  );
}

export const AppointmentSearchBackButton = memo(
  AppointmentSearchBackButtonComponent,
);
