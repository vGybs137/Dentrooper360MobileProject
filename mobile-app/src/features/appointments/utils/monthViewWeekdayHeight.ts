import { semantic } from "@/design-system";

export function monthViewWeekdayHeight(): number {
  return (
    semantic.type.label.lineHeight +
    semantic.space.stack.compact +
    semantic.space.stack.compact
  );
}
