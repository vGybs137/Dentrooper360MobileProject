import type { QuickAddMatchSpan } from "./quickAdd.types";

export function overlapsMatchedSpan(
  start: number,
  end: number,
  spans: QuickAddMatchSpan[],
): boolean {
  return spans.some((span) => start < span.end && end > span.start);
}
