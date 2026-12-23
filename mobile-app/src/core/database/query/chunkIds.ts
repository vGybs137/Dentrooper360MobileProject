import { ID_LOOKUP_CHUNK_SIZE } from "./idLookup.constants";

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
