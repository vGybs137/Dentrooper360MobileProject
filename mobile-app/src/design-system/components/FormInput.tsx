import { View } from "react-native";

import { cn } from "@/shared";

import { useFormFocusField } from "./FormFocusProvider";
import { ThemedText, type ThemedTextInputProps } from "./ThemedText";

const FORM_INPUT_CLASS = "w-full px-inline";
const FORM_MULTILINE_INPUT_CLASS = "min-h-[72px] w-full px-inline";

type FormInputProps = Omit<ThemedTextInputProps, "as"> & {
  hideInlineError?: boolean;
  onInputFocus?: () => void;
  onInputBlur?: () => void;
};

export function FormInput({
  multiline,
  hideInlineError,
  onInputFocus,
  onInputBlur,
  onFocus,
  onBlur,
  className,
  containerClassName,
  ...props
}: FormInputProps) {
  const {
    fieldRef,
    reportFocus,
    onInputBlur: contextBlur,
  } = useFormFocusField();

  return (
    <View ref={fieldRef} collapsable={false}>
      <ThemedText
        as="input"
        bottomSheetInput
        containerClassName={cn("min-h-0 w-full gap-0", containerClassName)}
        fieldVariant="bare"
        hideInlineError={hideInlineError}
        className={cn(
          multiline ? FORM_MULTILINE_INPUT_CLASS : FORM_INPUT_CLASS,
          className,
        )}
        multiline={multiline}
        onBlur={(event) => {
          contextBlur?.();
          onInputBlur?.();
          onBlur?.(event);
        }}
        onFocus={(event) => {
          onInputFocus?.();
          reportFocus();
          onFocus?.(event);
        }}
        {...props}
      />
    </View>
  );
}
