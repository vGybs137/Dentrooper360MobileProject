import { clinicSqliteFileUri } from "../clinicSqliteFileUri";
import { readSqliteHeader } from "./readSqliteHeader";

export type ClinicSqliteFileProbe = {
  readHeader: (dbName: string) => Uint8Array | null;
};

const productionProbe: ClinicSqliteFileProbe = {
  readHeader: (dbName) => readSqliteHeader(clinicSqliteFileUri(dbName)),
};

let probe: ClinicSqliteFileProbe = productionProbe;

export function readClinicSqliteFileHeader(dbName: string): Uint8Array | null {
  return probe.readHeader(dbName);
}

/** Replaces the file-header probe in hardening tests. Production never calls this. */
export function bindClinicSqliteFileProbe(
  next: ClinicSqliteFileProbe | null,
): void {
  probe = next ?? productionProbe;
}
