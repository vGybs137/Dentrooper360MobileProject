import { File } from "expo-file-system";

export type ClinicSqliteUriPresence = "absent" | "present" | "inaccessible";

/** Distinguishes confirmed absence from an inaccessible filesystem probe. */
export function inspectClinicSqliteUri(uri: string): ClinicSqliteUriPresence {
  try {
    return new File(uri).exists ? "present" : "absent";
  } catch {
    return "inaccessible";
  }
}
