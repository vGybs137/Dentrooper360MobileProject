import { requireNativeModule } from "expo";
import { Platform } from "react-native";

import { clinicSqliteFileUri } from "../clinicSqliteFileUri";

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
function excludeClinicFileFromBackup(uri: string): void {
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
