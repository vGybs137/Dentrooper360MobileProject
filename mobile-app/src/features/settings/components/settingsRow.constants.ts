import { semantic } from "@/design-system";

export const SETTINGS_ROW_CONTENT_STYLE = {
  flexDirection: "row" as const,
  alignItems: "center" as const,
  gap: semantic.space.gap.default,
  paddingHorizontal: semantic.space.inline.comfortable,
  paddingVertical: semantic.space.inset.comfortable,
  minHeight: semantic.size["control-lg"],
};
