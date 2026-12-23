import type { QuickAddSpanHit } from "./quickAdd.types";

export type QuickAddPattern<TContext, TValue> = {
  regex: RegExp;
  confidence: number;
  resolve: (match: RegExpMatchArray, context: TContext) => TValue | null;
};

/** Returns the first pattern (in priority order) that matches and resolves to a value. */
export function matchFirstPattern<TContext, TValue>(
  text: string,
  patterns: readonly QuickAddPattern<TContext, TValue>[],
  context: TContext,
): (QuickAddSpanHit & { value: TValue }) | null {
  for (const pattern of patterns) {
    const match = text.match(pattern.regex);
    if (!match || match.index == null) continue;
    const value = pattern.resolve(match, context);
    if (value == null) continue;
    return {
      start: match.index,
      end: match.index + match[0].length,
      confidence: pattern.confidence,
      value,
    };
  }

  return null;
}
