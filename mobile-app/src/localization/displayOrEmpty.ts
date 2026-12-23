/** Trimmed string display, or empty placeholder when blank. */
export function displayOrEmpty(
  value: string | null | undefined,
  emptyLabel: string,
): { value: string; empty: boolean } {
  const trimmed = value?.trim();
  if (!trimmed) {
    return { value: emptyLabel, empty: true };
  }

  return { value: trimmed, empty: false };
}
