import { clinicSqliteFileUri } from "../clinicSqliteFileUri";
import type { ClinicSqliteArtifactInspection } from "./clinicSqliteArtifacts.types";
import { inspectClinicSqliteArtifacts } from "./inspectClinicSqliteArtifacts";
import { readSqliteHeader } from "./readSqliteHeader";

export type ClinicSqliteFileProbe = {
  readHeader: (dbName: string) => Uint8Array | null;
  inspectArtifacts?: (dbName: string) => ClinicSqliteArtifactInspection;
};

const productionProbe: ClinicSqliteFileProbe = {
  readHeader: (dbName) => readSqliteHeader(clinicSqliteFileUri(dbName)),
  inspectArtifacts: (dbName) => inspectClinicSqliteArtifacts(dbName),
};

let probe: ClinicSqliteFileProbe = productionProbe;

function inspectionFromHeader(
  dbName: string,
): ClinicSqliteArtifactInspection {
  const header = probe.readHeader(dbName);
  if (!header) {
    return {
      main: "absent",
      header: null,
      leftoverPresent: false,
      inaccessible: false,
      allConfirmedAbsent: true,
    };
  }

  return {
    main: "present",
    header,
    leftoverPresent: false,
    inaccessible: false,
    allConfirmedAbsent: false,
  };
}

export function readClinicSqliteFileHeader(dbName: string): Uint8Array | null {
  return probe.readHeader(dbName);
}

export function inspectBoundClinicSqliteArtifacts(
  dbName: string,
): ClinicSqliteArtifactInspection {
  if (probe.inspectArtifacts) {
    return probe.inspectArtifacts(dbName);
  }
  if (probe !== productionProbe) {
    return inspectionFromHeader(dbName);
  }
  return inspectClinicSqliteArtifacts(dbName);
}

/** Replaces the file-header probe in hardening tests. Production never calls this. */
export function bindClinicSqliteFileProbe(
  next: ClinicSqliteFileProbe | null,
): void {
  probe = next ?? productionProbe;
}
