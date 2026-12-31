import type { Database } from "@nozbe/watermelondb";

import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import type { OperatorClinicLifecycleLease } from "./withOperatorClinicLifecycleLock";

type ClinicDatabaseOpener = (
  dbName: string,
  scope: ActiveOperatorScope,
  lease?: OperatorClinicLifecycleLease,
) => Promise<Database>;

async function openProductionClinicDatabase(
  dbName: string,
  scope: ActiveOperatorScope,
  lease?: OperatorClinicLifecycleLease,
): Promise<Database> {
  const { openClinicDatabase } = await import("./openClinicDatabase");
  return openClinicDatabase(dbName, scope, lease);
}

let opener: ClinicDatabaseOpener = openProductionClinicDatabase;

/** Opens one operator-scoped clinic database through the bound opener. */
export async function openBoundClinicDatabase(
  dbName: string,
  scope: ActiveOperatorScope,
  lease?: OperatorClinicLifecycleLease,
): Promise<Database> {
  return opener(dbName, scope, lease);
}

/**
 * Replaces the opener in hardening tests. Production code never calls this.
 */
export function bindClinicDatabaseOpener(
  next: ClinicDatabaseOpener | null,
): void {
  opener = next ?? openProductionClinicDatabase;
}
