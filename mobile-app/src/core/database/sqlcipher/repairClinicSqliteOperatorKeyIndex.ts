import { readClinicSqliteOperatorKeyIndex } from "./readClinicSqliteOperatorKeyIndex";
import { writeClinicSqliteOperatorKeyIndex } from "./writeClinicSqliteOperatorKeyIndex";

/** Adds a known v2 key name to the index when a previous write was interrupted. */
export async function repairClinicSqliteOperatorKeyIndex(
  name: string,
): Promise<void> {
  const index = await readClinicSqliteOperatorKeyIndex();
  if (!index.includes(name)) {
    await writeClinicSqliteOperatorKeyIndex([...index, name]);
  }
}
