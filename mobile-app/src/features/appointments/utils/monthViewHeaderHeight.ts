import { semantic } from "@/design-system";

export function monthViewHeaderHeight(): number {
  return (
    Math.max(semantic.size.touch, semantic.type.title.lineHeight) +
    semantic.space.stack.compact
  );
}
