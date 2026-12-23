import { ThemedIcon, type ThemedIconProps } from "./ThemedIcon";
import { InlineSelectLeadingSlot } from "./InlineSelectLeadingSlot";
import { INLINE_SELECT_LEADING_SLOT_SIZE } from "./inlineSelectLayout.constants";

type InlineSelectSymbolLeadingProps = {
  name: NonNullable<ThemedIconProps["name"]>;
  tone?: ThemedIconProps["tone"];
};

export function InlineSelectSymbolLeading({
  name,
  tone = "muted",
}: InlineSelectSymbolLeadingProps) {
  return (
    <InlineSelectLeadingSlot>
      <ThemedIcon
        dimension={INLINE_SELECT_LEADING_SLOT_SIZE}
        name={name}
        tone={tone}
      />
    </InlineSelectLeadingSlot>
  );
}
