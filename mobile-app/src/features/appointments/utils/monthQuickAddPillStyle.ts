import { semantic, type useNativeColors } from "@/design-system";

export function monthQuickAddPillStyle(native: ReturnType<typeof useNativeColors>) {
  return {
    flex: 1,
    flexDirection: "row" as const,
    alignItems: "center" as const,
    paddingLeft: semantic.space.inline.default,
    paddingRight: semantic.space.inline.compact,
    backgroundColor: native.calendar.quickAdd,
    borderRadius: semantic.radius.pill,
    // Soft lift so the field reads above the calendar in light mode.
    shadowColor: native.foreground.default,
    shadowOffset: { width: 0, height: 1 },
    shadowOpacity: 0.1,
    shadowRadius: 3,
    elevation: semantic.elevation.raised,
  };
}
