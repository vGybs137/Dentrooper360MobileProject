export type ClinicSqliteEncryptionVersion = "v1" | "v2";

export type ClinicSqliteEncryptionBinding = {
  version: ClinicSqliteEncryptionVersion;
  dbName: string;
  incarnation: string;
};

export type ClinicSqliteEncryptionProvenance =
  | "new"
  | "v1"
  | "v2"
  | "unknown";
