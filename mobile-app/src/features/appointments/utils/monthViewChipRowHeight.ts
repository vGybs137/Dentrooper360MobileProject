import { primitives, semantic } from "@/design-system";

export function monthViewChipRowHeight(): number {
  return semantic.space.stack.comfortable + primitives.space[2];
}
