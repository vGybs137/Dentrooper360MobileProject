import { memo } from "react";
import { View } from "react-native";

import { useFormFocusField } from "./FormFocusProvider";
import { InlineSelect, type InlineSelectProps } from "./InlineSelect";

type FormInlineSelectProps = InlineSelectProps & {
  onBeforeSearchFocus?: () => void;
};

function FormInlineSelectComponent({
  onBeforeSearchFocus,
  onSearchFocus,
  onSearchBlur,
  ...props
}: FormInlineSelectProps) {
  const { fieldRef, reportFocus, onInputBlur: contextBlur } =
    useFormFocusField();

  return (
    <View ref={fieldRef} collapsable={false} className="w-full">
      <InlineSelect
        onSearchBlur={() => {
          contextBlur?.();
          onSearchBlur?.();
        }}
        onSearchFocus={() => {
          onBeforeSearchFocus?.();
          reportFocus(onSearchFocus);
        }}
        {...props}
      />
    </View>
  );
}

export const FormInlineSelect = memo(FormInlineSelectComponent);
