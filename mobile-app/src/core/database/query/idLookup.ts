/** SQLite default host parameter limit is 999. Stay under it. */
export const ID_LOOKUP_CHUNK_SIZE = 400;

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

export function chunkIds(
  ids: readonly string[],
  size = ID_LOOKUP_CHUNK_SIZE,
): string[][] {
  if (size <= 0) {
    throw new Error("chunk size must be positive");
  }

  if (ids.length === 0) {
    return [];
  }

  const chunks: string[][] = [];
  for (let index = 0; index < ids.length; index += size) {
    chunks.push(ids.slice(index, index + size));
  }

  return chunks;
}

export function rawColumnId(
  record: { _raw: object },
  column: string,
): string | null {
  const value = (record._raw as Record<string, unknown>)[column];
  if (typeof value !== "string") {
    return null;
  }

  const trimmed = value.trim();
  return trimmed.length > 0 ? trimmed : null;
}
