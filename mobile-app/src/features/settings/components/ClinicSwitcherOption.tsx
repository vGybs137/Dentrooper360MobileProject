import { useTranslation } from "react-i18next";
import { View } from "react-native";

import { Button, ThemedIcon, deleteIcon } from "@/design-system";

import { PROFILE_OPTION_HEIGHT } from "../constants/settingsProfile.constants";
import { ClinicOptionSummary } from "./ClinicOptionSummary";

type ClinicSwitcherOptionProps = {
  label: string;
  clinicName: string;
  initials: string;
  initialsColors: { background: string; foreground: string };
  canSelect: boolean;
  busy: boolean;
  onSelect: () => void;
  onRemove: () => void;
};

export function ClinicSwitcherOption({
  label,
  clinicName,
  initials,
  initialsColors,
  canSelect,
  busy,
  onSelect,
  onRemove,
}: ClinicSwitcherOptionProps) {
  const { t } = useTranslation(["settings"]);

  return (
    <View
      style={{
        minHeight: PROFILE_OPTION_HEIGHT,
        flexDirection: "row",
        alignItems: "center",
      }}
    >
      <Button
        accessibilityLabel={label}
        accessibilityState={{ disabled: !canSelect }}
        className="w-full"
        disabled={!canSelect}
        onPress={onSelect}
        ripple={canSelect}
        size="none"
        style={{ flex: 1, minHeight: PROFILE_OPTION_HEIGHT }}
        tone="neutral"
        variant="ghost"
      >
        <ClinicOptionSummary
          clinicName={clinicName}
          dimmed={!canSelect}
          initials={initials}
          initialsColors={initialsColors}
          label={label}
        />
      </Button>
      <Button
        accessibilityLabel={t("settings:clinics.removeTitle")}
        disabled={busy}
        hitSlop={8}
        onPress={() => {
          if (busy) {
            return;
          }
          onRemove();
        }}
        size="sm"
        tone="alert"
        variant="ghost"
      >
        <ThemedIcon name={deleteIcon} tone="alert" />
      </Button>
    </View>
  );
}
