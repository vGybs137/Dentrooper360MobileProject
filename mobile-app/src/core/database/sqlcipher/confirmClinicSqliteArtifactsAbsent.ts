import { inspectBoundClinicSqliteArtifacts } from "./clinicSqliteFileProbe";

/**
 * True only when the main database, WAL/SHM/journal sidecars and migration
 * leftovers are confirmed absent. Access failures and leftovers fail closed.
 */
export function confirmClinicSqliteArtifactsAbsent(dbName: string): boolean {
  return inspectBoundClinicSqliteArtifacts(dbName).allConfirmedAbsent;
}
