import { SQLITE_PLAINTEXT_HEADER } from "./sqliteHeader.constants";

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
