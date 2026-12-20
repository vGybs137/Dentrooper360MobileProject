import { useMemo } from "react";
import { useTranslation } from "react-i18next";

import { Button, ThemedIcon, semantic } from "@/design-system";

type MonthQuickAddSubmitButtonProps = {
  canSubmit: boolean;
  onPress: () => void;
};

export function MonthQuickAddSubmitButton({ canSubmit, onPress }: MonthQuickAddSubmitButtonProps) {
  const { t } = useTranslation(["schedule", "common", "a11y"]);
  const plusHitStyle = useMemo(
    () => ({
      width: semantic.size.control,
      height: semantic.size.control,
      alignItems: "center" as const,
      justifyContent: "center" as const,
      opacity: canSubmit ? 1 : semantic.opacity.disabled,
    }),
    [canSubmit],
  );

  return (
    <Button
      accessibilityLabel={t("a11y:addAppointment")}
      accessibilityState={{ disabled: !canSubmit }}
      disabled={!canSubmit}
      hitSlop={8}
      onPress={onPress}
      size="none"
      style={plusHitStyle}
      tone="neutral"
      variant="ghost"
    >
      <ThemedIcon
        dimension={22}
        name={{
          ios: "plus",
          android: "add",
          web: "add",
        }}
      />
    </Button>
  );
}
