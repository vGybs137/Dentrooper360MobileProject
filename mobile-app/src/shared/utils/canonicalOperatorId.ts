const OPERATOR_ID_PATTERN =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;

/**
 * Internal operator ids are UUIDs. Missing or malformed values fail closed.
 */
export function canonicalOperatorId(
  operatorId: string | null | undefined,
): string | null {
  const trimmed = operatorId?.trim().toLowerCase();
  if (!trimmed || !OPERATOR_ID_PATTERN.test(trimmed)) {
    return null;
  }

  return trimmed;
}
