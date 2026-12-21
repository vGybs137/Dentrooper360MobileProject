export function uniqueTrimmedIds(
  ids: readonly (string | null | undefined)[],
): string[] {
  const seen = new Set<string>();
  const unique: string[] = [];

  for (const id of ids) {
    if (typeof id !== "string") {
      continue;
    }

    const trimmed = id.trim();
    if (!trimmed || seen.has(trimmed)) {
      continue;
    }

    seen.add(trimmed);
    unique.push(trimmed);
  }

  return unique;
}
