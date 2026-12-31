import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { CLINIC_SQLITE_OPERATOR_KEY_PREFIX } from "./clinicSqliteKeyStorage.constants";

const SECURE_STORE_KEY = /^[A-Za-z0-9._-]+$/;

/**
 * Collision-safe SecureStore name for one customer/operator SQLCipher key.
 * Canonical identifiers are used; the name is never derived from credentials.
 */
export function clinicSqliteOperatorKeyName(
  customerId: string,
  operatorId: string,
): string {
  const customer = canonicalCustomerId(customerId);
  const operator = canonicalOperatorId(operatorId);
  if (!customer || !operator) {
    throw new Error(
      "customerId and operatorId are required to name a clinic database key.",
    );
  }
  if (customer.includes(".") || operator.includes(".")) {
    throw new Error("Clinic database key identifiers must be collision-safe.");
  }

  const name = `${CLINIC_SQLITE_OPERATOR_KEY_PREFIX}.${customer}.${operator}`;
  if (!SECURE_STORE_KEY.test(name)) {
    throw new Error("Clinic database key name is not SecureStore-safe.");
  }

  return name;
}
