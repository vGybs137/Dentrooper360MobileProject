import { File } from "expo-file-system";

/**
 * Reads a 16-byte SQLite header from a file that is already known to exist.
 * Unreadable or short headers fail closed instead of looking like absence.
 */
export function readPresentSqliteHeader(uri: string): Uint8Array {
  const file = new File(uri);
  const handle = file.open();
  try {
    const header = handle.readBytes(16);
    if (!header || header.length < 16) {
      throw new Error(
        "Clinic database header is unreadable. The file was left in place.",
      );
    }
    return header;
  } finally {
    handle.close();
  }
}
