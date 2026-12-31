function normalizeDbNamePart(value: string, label: string): string {
  const normalized = value.trim().toLowerCase().replace(/[^a-z0-9]/g, "");
  if (!normalized) {
    throw new Error(`${label} is required to build a clinic database name.`);
  }

  return normalized;
}

/** Legacy clinic-wide filename. Never opened for an operator session. */
export function clinicDbNameForCustomer(customerId: string): string {
  return `clinic_${normalizeDbNamePart(customerId, "customerId")}`;
}

/**
 * One physical WatermelonDB file per customer/operator pair.
 * Hyphens are stripped so the filename stays collision-safe and filesystem-safe.
 */
export function clinicDbNameForOperator(
  customerId: string,
  operatorId: string,
): string {
  return `clinic_${normalizeDbNamePart(customerId, "customerId")}_${normalizeDbNamePart(operatorId, "operatorId")}`;
}
