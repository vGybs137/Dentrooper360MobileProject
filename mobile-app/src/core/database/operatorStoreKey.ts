import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

const STORE_KEY_SEPARATOR = "::";

/**
 * Registry and handle key for one physical customer/operator database.
 */
export function operatorStoreKey(
  customerId: string | null | undefined,
  operatorId: string | null | undefined,
): string | null {
  const customer = canonicalCustomerId(customerId);
  const operator = canonicalOperatorId(operatorId);
  if (!customer || !operator) {
    return null;
  }

  return `${customer}${STORE_KEY_SEPARATOR}${operator}`;
}

export function customerIdFromOperatorStoreKey(
  storeKey: string | null | undefined,
): string | null {
  if (!storeKey) {
    return null;
  }

  const separator = storeKey.indexOf(STORE_KEY_SEPARATOR);
  if (separator <= 0) {
    return canonicalCustomerId(storeKey);
  }

  return canonicalCustomerId(storeKey.slice(0, separator));
}

export function operatorIdFromOperatorStoreKey(
  storeKey: string | null | undefined,
): string | null {
  if (!storeKey) {
    return null;
  }

  const separator = storeKey.indexOf(STORE_KEY_SEPARATOR);
  if (separator <= 0) {
    return null;
  }

  return canonicalOperatorId(storeKey.slice(separator + STORE_KEY_SEPARATOR.length));
}
