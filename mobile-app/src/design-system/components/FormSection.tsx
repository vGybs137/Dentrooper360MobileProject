import { memo, type ReactNode } from "react";
import { View } from "react-native";

import { FormSectionErrorTrigger } from "./FormSectionErrorTrigger";

type FormSectionProps = {
  children: ReactNode;
  errors: readonly string[];
  showErrors: boolean;
  errorTitle: string;
  errorAccessibilityLabel: string;
};

function FormSectionComponent({
  children,
  errors,
  showErrors,
  errorTitle,
  errorAccessibilityLabel,
}: FormSectionProps) {
  const hasErrors = showErrors && errors.length > 0;

  return (
    <View className="w-full flex-row items-center gap-2">
      <View className="min-w-0 flex-1">{children}</View>
      {hasErrors ? (
        <View className="shrink-0 self-center">
          <FormSectionErrorTrigger
            accessibilityLabel={errorAccessibilityLabel}
            errors={errors}
            title={errorTitle}
          />
        </View>
      ) : null}
    </View>
  );
}

export const FormSection = memo(FormSectionComponent);
