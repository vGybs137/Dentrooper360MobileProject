import { View } from "react-native";

import { ColorSwatch } from "./ColorSwatch";
import { InlineSelectLeadingSlot } from "./InlineSelectLeadingSlot";
import {
  INLINE_SELECT_LEADING_SWATCH_NUDGE_X,
  INLINE_SELECT_LEADING_SWATCH_SIZE,
} from "./inlineSelectLayout.constants";

type InlineSelectColorLeadingProps = {
  color?: string;
};

export function InlineSelectColorLeading({
  color,
}: InlineSelectColorLeadingProps) {
  return (
    <InlineSelectLeadingSlot>
      <View style={{ marginLeft: INLINE_SELECT_LEADING_SWATCH_NUDGE_X }}>
        {color ? (
          <ColorSwatch color={color} size={INLINE_SELECT_LEADING_SWATCH_SIZE} />
        ) : (
          <View
            className="rounded-full bg-foreground-muted"
            style={{
              width: INLINE_SELECT_LEADING_SWATCH_SIZE,
              height: INLINE_SELECT_LEADING_SWATCH_SIZE,
            }}
          />
        )}
      </View>
    </InlineSelectLeadingSlot>
  );
}
