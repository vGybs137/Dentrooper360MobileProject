import type { Database } from "@nozbe/watermelondb";

type ClinicDatabaseOpener = (dbName: string) => Promise<Database>;

async function openProductionClinicDatabase(dbName: string): Promise<Database> {
  const { openClinicDatabase } = await import("./openClinicDatabase");
  return openClinicDatabase(dbName);
}

let opener: ClinicDatabaseOpener = openProductionClinicDatabase;

/** Opens one operator-scoped clinic database through the bound opener. */
export async function openBoundClinicDatabase(
  dbName: string,
): Promise<Database> {
  return opener(dbName);
}

/**
 * Replaces the opener in hardening tests. Production code never calls this.
 */
export function bindClinicDatabaseOpener(
  next: ClinicDatabaseOpener | null,
): void {
  opener = next ?? openProductionClinicDatabase;
}
