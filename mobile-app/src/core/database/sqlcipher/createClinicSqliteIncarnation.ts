import * as Crypto from "expo-crypto";

/** New lifecycle identity for a created or rebound operator database. */
export function createClinicSqliteIncarnation(): string {
  return Crypto.randomUUID();
}
