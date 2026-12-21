const CLINIC_SQLITE_KEY_HEX = /^[0-9a-f]{64}$/;

export function isClinicSqliteKeyHex(value: string): boolean {
  return CLINIC_SQLITE_KEY_HEX.test(value);
}
