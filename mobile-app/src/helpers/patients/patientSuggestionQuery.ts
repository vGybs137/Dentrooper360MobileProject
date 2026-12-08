/** How many SQL candidates to load before the in-memory name/phone filter. */
export const PATIENT_SUGGESTION_CANDIDATE_LIMIT = 40;

/**
 * LIKE patterns for a quick-add name fragment.
 * The full string and each token are included so "Jane Doe" can match
 * separate first and last name columns. `%` and `_` are stripped so the
 * user cannot widen the pattern.
 */
export function patientSuggestionLikePatterns(search: string): string[] {
  const sanitized = search.trim().replace(/[%_]/g, "");
  if (sanitized.length < 2) {
    return [];
  }

  const patterns = new Set<string>();
  patterns.add(`%${sanitized}%`);

  for (const token of sanitized.split(/\s+/)) {
    if (token.length >= 2) {
      patterns.add(`%${token}%`);
    }
  }

  return [...patterns];
}
