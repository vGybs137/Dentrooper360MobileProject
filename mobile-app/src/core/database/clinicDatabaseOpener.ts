import type { Database } from "@nozbe/watermelondb";

import type { ActiveOperatorScope } from "./readActiveOperatorScope";

type ClinicDatabaseOpener = (
  dbName: string,
  scope: ActiveOperatorScope,
) => Promise<Database>;

async function openProductionClinicDatabase(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<Database> {
  const { openClinicDatabase } = await import("./openClinicDatabase");
  return openClinicDatabase(dbName, scope);
}

let opener: ClinicDatabaseOpener = openProductionClinicDatabase;

/** Opens one operator-scoped clinic database through the bound opener. */
export async function openBoundClinicDatabase(
  dbName: string,
  scope: ActiveOperatorScope,
): Promise<Database> {
  return opener(dbName, scope);
}

/**
 * Replaces the opener in hardening tests. Production code never calls this.
 */
export function bindClinicDatabaseOpener(
  next: ClinicDatabaseOpener | null,
): void {
  opener = next ?? openProductionClinicDatabase;
}
