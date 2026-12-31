/** Encodes a 32-byte SQLCipher key as lowercase hex. Does not log the bytes. */
export function bytesToClinicSqliteKeyHex(bytes: Uint8Array): string {
  if (bytes.length !== 32) {
    throw new Error("Clinic database keys must be 32 bytes.");
  }

  let hex = "";
  for (const byte of bytes) {
    hex += byte.toString(16).padStart(2, "0");
  }
  return hex;
}
