/** First 16 bytes of an unencrypted SQLite database, including the trailing NUL. */
export const SQLITE_PLAINTEXT_HEADER = "SQLite format 3\0";

export function isPlaintextSqliteHeader(bytes: Uint8Array): boolean {
  if (bytes.length < SQLITE_PLAINTEXT_HEADER.length) {
    return false;
  }

  for (let index = 0; index < SQLITE_PLAINTEXT_HEADER.length; index += 1) {
    if (bytes[index] !== SQLITE_PLAINTEXT_HEADER.charCodeAt(index)) {
      return false;
    }
  }

  return true;
}
