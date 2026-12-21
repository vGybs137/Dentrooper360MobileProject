import { documentDirectory } from "expo-file-system/legacy";
import { Platform } from "react-native";

/**
 * Resolves the on-disk URI for a WatermelonDB SQLite file (JSI adapter).
 * iOS: Documents/{dbName}.db
 * Android JSI: strips "/databases" from Context.getDatabasePath → app data root.
 */
export function clinicSqliteFileUri(dbName: string): string {
  const name = dbName.trim();
  if (!name) {
    throw new Error("dbName is required");
  }

  if (Platform.OS === "ios") {
    const root = documentDirectory ?? "";
    return `${root}${name}.db`;
  }

  if (Platform.OS === "android") {
    const docs = documentDirectory ?? "";
    // file:///data/user/0/<pkg>/files/ → file:///data/user/0/<pkg>/
    const appRoot = docs.replace(/files\/?$/, "");
    return `${appRoot}${name}.db`;
  }

  // Web / unknown: best-effort under documentDirectory.
  const root = documentDirectory ?? "";
  return `${root}${name}.db`;
}
