export type ClinicSqliteArtifactStatus =
  | "absent"
  | "present"
  | "unreadable"
  | "inaccessible";

export type ClinicSqliteArtifactInspection = {
  main: ClinicSqliteArtifactStatus;
  header: Uint8Array | null;
  leftoverPresent: boolean;
  inaccessible: boolean;
  allConfirmedAbsent: boolean;
};
