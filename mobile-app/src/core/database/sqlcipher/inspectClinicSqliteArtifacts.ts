import { clinicSqliteFileUri } from "../clinicSqliteFileUri";

import type { ClinicSqliteArtifactInspection } from "./clinicSqliteArtifacts.types";
import { clinicSqliteArtifactUris } from "./clinicSqliteArtifactUris";
import { inspectClinicSqliteUri } from "./inspectClinicSqliteUri";
import { readPresentSqliteHeader } from "./readPresentSqliteHeader";

/**
 * Inspects the operator database and its SQLite sidecars.
 * A missing or unreadable header is never treated as proof of absence.
 */
export function inspectClinicSqliteArtifacts(
  dbName: string,
): ClinicSqliteArtifactInspection {
  const databaseUri = clinicSqliteFileUri(dbName);
  const artifactUris = clinicSqliteArtifactUris(databaseUri);
  let leftoverPresent = false;
  let inaccessible = false;

  for (const uri of artifactUris) {
    const presence = inspectClinicSqliteUri(uri);
    if (presence === "inaccessible") {
      inaccessible = true;
      continue;
    }
    if (presence === "present" && uri !== databaseUri) {
      leftoverPresent = true;
    }
  }

  if (inaccessible) {
    return {
      main: "inaccessible",
      header: null,
      leftoverPresent,
      inaccessible: true,
      allConfirmedAbsent: false,
    };
  }

  const mainPresence = inspectClinicSqliteUri(databaseUri);
  if (mainPresence === "absent") {
    return {
      main: "absent",
      header: null,
      leftoverPresent,
      inaccessible: false,
      allConfirmedAbsent: !leftoverPresent,
    };
  }

  try {
    const header = readPresentSqliteHeader(databaseUri);
    return {
      main: "present",
      header,
      leftoverPresent,
      inaccessible: false,
      allConfirmedAbsent: false,
    };
  } catch {
    return {
      main: "unreadable",
      header: null,
      leftoverPresent,
      inaccessible: false,
      allConfirmedAbsent: false,
    };
  }
}
