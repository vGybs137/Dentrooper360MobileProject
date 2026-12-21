const TRAILING_STOP_WORDS = new Set([
  "at",
  "on",
  "in",
  "for",
  "with",
  "today",
  "tomorrow",
  "am",
  "pm",
  "a.m.",
  "p.m.",
  "noon",
  "midnight",
  "this",
  "next",
]);

/**
 * Trailing name-like fragment from freeform quick-add text.
 * Skips trailing time/date glue words and tokens that contain digits.
 */
export function derivePatientSuggestionQuery(text: string): string {
  const trimmed = text.trim();
  if (trimmed.length < 2) {
    return "";
  }

  const words = trimmed.split(/\s+/);
  const nameWords: string[] = [];

  for (let index = words.length - 1; index >= 0 && nameWords.length < 3; index -= 1) {
    const word = words[index] ?? "";
    if (!word) {
      continue;
    }
    if (/\d/.test(word)) {
      break;
    }

    const stopKey = word.toLowerCase().replace(/[^a-z']/gi, "");
    if (stopKey && TRAILING_STOP_WORDS.has(stopKey)) {
      break;
    }

    nameWords.unshift(word);
  }

  const query = nameWords.join(" ").trim();
  return query.length >= 2 ? query : "";
}
