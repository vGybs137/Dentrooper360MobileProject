import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { lookupClinicRegistryEntry } from "./registry/lookupClinicRegistryEntry";

/** Returns the verified filename of a warm operator store. */
export async function readWarmOperatorClinicDbName(
  customerId: string,
  operatorId: string,
): Promise<string | null> {
  const entry = await lookupClinicRegistryEntry(customerId, operatorId);
  if (!entry?.isWarm) {
    return null;
  }
  return assertOperatorClinicDbName(customerId, operatorId, entry.dbName);
}
