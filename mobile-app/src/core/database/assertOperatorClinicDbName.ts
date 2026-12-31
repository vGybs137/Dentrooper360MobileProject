import { clinicDbNameForOperator } from "./clinicDbNames";
import { isLegacyClinicDbName } from "./isLegacyClinicDbName";

/**
 * Binds a registry or open request to the deterministic operator filename.
 * Rejects legacy, empty and mismatched names.
 */
export function assertOperatorClinicDbName(
  customerId: string,
  operatorId: string,
  dbName: string | null | undefined,
): string {
  const expected = clinicDbNameForOperator(customerId, operatorId);
  const actual = dbName?.trim() ?? "";
  if (!actual || isLegacyClinicDbName(actual) || actual !== expected) {
    throw new Error(
      "Refusing to use a clinical database that is not bound to the signed-in operator.",
    );
  }

  return expected;
}
