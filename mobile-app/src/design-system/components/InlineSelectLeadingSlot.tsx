import type { ReactNode } from "react";
import { View } from "react-native";

import { INLINE_SELECT_LEADING_SLOT_SIZE } from "./inlineSelectLayout.constants";

type InlineSelectLeadingSlotProps = {
  children: ReactNode;
};

export function InlineSelectLeadingSlot({
  children,
}: InlineSelectLeadingSlotProps) {
  return (
    <View
      className="shrink-0 items-center justify-center"
      style={{
        width: INLINE_SELECT_LEADING_SLOT_SIZE,
        height: INLINE_SELECT_LEADING_SLOT_SIZE,
      }}
    >
      {children}
    </View>
  );
}
