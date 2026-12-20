import { memo, useMemo } from "react";
import { useTranslation } from "react-i18next";
import { View } from "react-native";

import { infoIcon } from "../icons";
import { ActionMenu } from "./ActionMenu";
import { ThemedIcon } from "./ThemedIcon";

type FormSectionErrorTriggerProps = {
  errors: readonly string[];
  title: string;
  accessibilityLabel?: string;
};

function FormSectionErrorTriggerComponent({
  errors,
  title,
  accessibilityLabel,
}: FormSectionErrorTriggerProps) {
  const { t } = useTranslation("a11y");
  const resolvedAccessibilityLabel =
    accessibilityLabel ?? t("a11y:showSectionErrors");
  const items = useMemo(
    () =>
      errors.map((label, index) => ({
        key: String(index),
        label,
        tone: "alert" as const,
        onPress: () => {},
      })),
    [errors],
  );

  return (
    <ActionMenu
      accessibilityLabel={resolvedAccessibilityLabel}
      align="left"
      itemVariant="message"
      items={items}
      title={title}
      trigger={
        <View className="size-5 items-center justify-center">
          <ThemedIcon dimension={20} name={infoIcon} tone="alert" />
        </View>
      }
    />
  );
}

export const FormSectionErrorTrigger = memo(FormSectionErrorTriggerComponent);
