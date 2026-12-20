import { requireNativeModule } from "expo";
import { Platform } from "react-native";

import { clinicSqliteFileUri } from "@/core/database/clinicSqliteFiles";
import { LEGACY_CLINIC_DB_NAME } from "@/core/database/clinicDbNames";
import { loadClinicRegistry } from "@/core/database/ClinicRegistry";

type ClinicFileProtectionModule = {
  excludeFromBackup(uri: string): boolean;
};

function sidecarUris(dbUri: string): string[] {
  return [`${dbUri}-wal`, `${dbUri}-shm`, `${dbUri}-journal`];
}

function nativeModule(): ClinicFileProtectionModule | null {
  if (Platform.OS !== "ios") {
    return null;
  }

  try {
    return requireNativeModule<ClinicFileProtectionModule>("ClinicFileProtection");
  } catch (error) {
    console.warn(
      "[ClinicSqlite] Backup exclusion is unavailable until the app is rebuilt.",
      error,
    );
    return null;
  }
}

/** iOS: exclude the file from backup and mark it complete-protected. Missing files are ignored. */
export function excludeClinicFileFromBackup(uri: string): void {
  const native = nativeModule();
  if (!native) {
    return;
  }

  try {
    native.excludeFromBackup(uri);
  } catch (error) {
    console.warn(`[ClinicSqlite] Could not exclude ${uri} from backup`, error);
  }
}

export function protectClinicSqliteFiles(dbName: string): void {
  const dbUri = clinicSqliteFileUri(dbName);
  excludeClinicFileFromBackup(dbUri);
  for (const uri of sidecarUris(dbUri)) {
    excludeClinicFileFromBackup(uri);
  }
}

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
    console.warn("[ClinicSqlite] Could not list clinic files to exclude from backup", error);
  }

  for (const dbName of names) {
    protectClinicSqliteFiles(dbName);
  }
}
