/** Digits-only E.164-style number (country code + national number, no +). */
export function patientPhoneDigits(
  countryCode: string | null | undefined,
  phoneNumber: string | null | undefined,
): string | null {
  const digits = [countryCode, phoneNumber]
    .filter(Boolean)
    .join("")
    .replace(/\D/g, "");
  return digits.length > 0 ? digits : null;
}
