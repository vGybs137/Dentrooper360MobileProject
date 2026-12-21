/** Clinic ids are GUIDs. Servers emit lowercase; QR payloads often do not. */
export function canonicalCustomerId(
  customerId: string | null | undefined,
): string | null {
  const trimmed = customerId?.trim();
  if (!trimmed) {
    return null;
  }

  return trimmed.toLowerCase();
}
