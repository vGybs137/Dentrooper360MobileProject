/** Locates a normalized phrase and maps it back to offsets in the original text. */
export function findNormalizedPhrase(
  haystackNorm: string,
  original: string,
  phraseNorm: string,
): { start: number; end: number } | null {
  if (!phraseNorm || phraseNorm.length < 2) return null;

  const index = haystackNorm.indexOf(phraseNorm);
  if (index < 0) return null;

  // Map normalized index back approximately via token walk on original.
  // Prefer searching the original case-insensitively with flexible whitespace.
  const pattern = phraseNorm
    .split(" ")
    .map((token) => token.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"))
    .join("\\s+");
  const match = original.match(new RegExp(pattern, "i"));
  if (!match || match.index == null) {
    // Fallback: use normalized offsets clipped to original length.
    const start = Math.min(index, original.length);
    const end = Math.min(start + phraseNorm.length, original.length);
    return { start, end };
  }
  return { start: match.index, end: match.index + match[0].length };
}
