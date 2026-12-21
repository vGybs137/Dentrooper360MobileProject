import { Q } from "@nozbe/watermelondb";
import type { Database, Model } from "@nozbe/watermelondb";

import { chunkIds } from "./chunkIds";
import { ID_LOOKUP_CHUNK_SIZE } from "./idLookup.constants";
import { uniqueTrimmedIds } from "./uniqueTrimmedIds";

/**
 * One query per id chunk instead of a relation fetch per row.
 * Missing ids are absent from the map (same as a failed relation fetch).
 */
export async function fetchRecordsByIds<T extends Model>(
  database: Database,
  table: string,
  ids: readonly (string | null | undefined)[],
): Promise<Map<string, T>> {
  const unique = uniqueTrimmedIds(ids);
  const byId = new Map<string, T>();
  if (unique.length === 0) {
    return byId;
  }

  const batches = await Promise.all(
    chunkIds(unique, ID_LOOKUP_CHUNK_SIZE).map((chunk) =>
      database
        .get<T>(table)
        .query(Q.where("id", Q.oneOf(chunk)))
        .fetch(),
    ),
  );

  for (const batch of batches) {
    for (const record of batch) {
      byId.set(record.id, record);
    }
  }

  return byId;
}
