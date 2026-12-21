export function clinicDbNameForCustomer(customerId: string): string {
  const normalized = customerId.trim().toLowerCase().replace(/[^a-z0-9]/g, "");
  if (!normalized) {
    throw new Error("customerId is required to build a clinic database name.");
  }

  return `clinic_${normalized}`;
}
