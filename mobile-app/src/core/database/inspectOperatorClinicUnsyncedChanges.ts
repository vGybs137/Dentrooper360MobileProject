import type { Database } from "@nozbe/watermelondb";
import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import type { OpenClinicHandle } from "./openClinicHandle.types";

/**
 * Establishes pending-work status for one operator store.
 * A missing handle is not treated as proof that the store is clean.
 */
export async function inspectOperatorClinicUnsyncedChanges(
  handle: OpenClinicHandle | undefined,
  openForInspection: () => Promise<Database>,
): Promise<boolean> {
  try {
    const database = handle?.database ?? (await openForInspection());
    return watermelonHasUnsyncedChanges({ database });
  } catch (error) {
    if (error instanceof Error) {
      throw error;
    }
    throw new Error(
      "Cannot establish pending-work status for this clinic database.",
    );
  }
}
