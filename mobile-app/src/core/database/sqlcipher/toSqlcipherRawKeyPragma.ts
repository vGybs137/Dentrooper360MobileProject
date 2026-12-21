import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";

/** SQLCipher raw 256-bit key. Hex is validated so the statement cannot be injected. */
export function toSqlcipherRawKeyPragma(hexKey: string): string {
  if (!isClinicSqliteKeyHex(hexKey)) {
    throw new Error("Clinic database key is not a 32-byte hex string.");
  }

  return `PRAGMA key = "x'${hexKey}'"`;
}
