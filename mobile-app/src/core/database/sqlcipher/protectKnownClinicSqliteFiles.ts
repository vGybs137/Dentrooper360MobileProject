import { Platform } from "react-native";

import { LEGACY_CLINIC_DB_NAME } from "../clinicDbNames.constants";
import { loadClinicRegistry } from "../registry/loadClinicRegistry";
import { protectClinicSqliteFiles } from "./protectClinicSqliteFiles";

/** Re-apply backup exclusion to clinic files already on disk. iOS can clear the flag. */
export async function protectKnownClinicSqliteFiles(): Promise<void> {
  if (Platform.OS !== "ios") {
    return;
  }

  const names = new Set<string>([LEGACY_CLINIC_DB_NAME]);
  try {
    const registry = await loadClinicRegistry();
    for (const entry of Object.values(registry.clinics)) {
      if (entry.dbName) {
        names.add(entry.dbName);
      }
    }
  } catch (error) {
    console.warn(
      "[ClinicSqlite] Could not list clinic files to exclude from backup",
      error,
    );
  }

  for (const dbName of names) {
    protectClinicSqliteFiles(dbName);
  }
}
