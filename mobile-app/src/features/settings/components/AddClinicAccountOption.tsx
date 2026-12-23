import { useTranslation } from "react-i18next";
import { View } from "react-native";

import { Button, ThemedIcon, ThemedText, personAddIcon, semantic } from "@/design-system";

import { PROFILE_OPTION_HEIGHT } from "../constants/settingsProfile.constants";

type AddClinicAccountOptionProps = {
  disabled: boolean;
  onPress: () => void;
};

export function AddClinicAccountOption({ disabled, onPress }: AddClinicAccountOptionProps) {
  const { t } = useTranslation(["settings"]);

  return (
    <Button
      accessibilityLabel={t("settings:profile.addAccount")}
      className="w-full"
      disabled={disabled}
      onPress={onPress}
      ripple={!disabled}
      size="none"
      style={{ minHeight: PROFILE_OPTION_HEIGHT }}
      tone="neutral"
      variant="ghost"
    >
      <View
        style={{
          width: "100%",
          flexDirection: "row",
          alignItems: "center",
          gap: semantic.space.gap.default,
          paddingHorizontal: semantic.space.inline.comfortable,
          paddingVertical: semantic.space.stack.compact,
          opacity: disabled ? 0.5 : 1,
        }}
      >
        <View
          className="items-center justify-center rounded-pill bg-brand-subtle"
          style={{
            width: semantic.size.touch,
            height: semantic.size.touch,
          }}
        >
          <ThemedIcon name={personAddIcon} tone="brand" />
        </View>
        <View
          style={{
            flex: 1,
            minWidth: 0,
            gap: semantic.space.gap.compact,
          }}
        >
          <ThemedText className="font-semibold" numberOfLines={1} tone="brand" variant="body">
            {t("settings:profile.addAccount")}
          </ThemedText>
          <ThemedText numberOfLines={1} tone="muted" variant="label">
            {t("settings:profile.addAccountDescription")}
          </ThemedText>
        </View>
      </View>
    </Button>
  );
}
