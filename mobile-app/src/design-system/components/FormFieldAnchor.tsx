import type { ReactNode } from "react";
import { View } from "react-native";

import { useFormFocusField } from "./FormFocusProvider";

type FormFieldAnchorProps = {
  children: ReactNode;
  onFocus?: () => void;
  onBlur?: () => void;
};

export function FormFieldAnchor({
  children,
  onFocus,
  onBlur,
}: FormFieldAnchorProps) {
  const { fieldRef } = useFormFocusField();

  return (
    <View
      ref={fieldRef}
      collapsable={false}
      onBlur={onBlur}
      onFocus={onFocus}
    >
      {children}
    </View>
  );
}
