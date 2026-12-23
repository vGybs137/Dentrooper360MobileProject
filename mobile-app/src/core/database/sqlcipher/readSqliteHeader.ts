import { File } from "expo-file-system";

export function readSqliteHeader(uri: string): Uint8Array | null {
  const file = new File(uri);
  if (!file.exists) {
    return null;
  }

  const handle = file.open();
  try {
    return handle.readBytes(16);
  } finally {
    handle.close();
  }
}
