import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { readSavedOperatorIdentity } from "../readSavedOperatorIdentity";
import { lookupClinicRegistryEntry } from "./lookupClinicRegistryEntry";

/** Milliseconds since epoch, or null if this operator store has never synced successfully. */
export async function getClinicLastSuccessfulSyncAt(
  customerId: string,
  operatorId?: string | null,
): Promise<number | null> {
  const id = canonicalCustomerId(customerId);
  const saved = readSavedOperatorIdentity();
  const resolvedOperatorId =
    canonicalOperatorId(operatorId) ??
    (saved?.customerId === id ? saved.operatorId : null);
  if (!id || !resolvedOperatorId) {
    return null;
  }

  const entry = await lookupClinicRegistryEntry(id, resolvedOperatorId);
  const raw =
    entry?.operatorId === resolvedOperatorId ? entry.lastSuccessfulSyncAt : null;
  if (!raw) {
    return null;
  }

  const parsed = Date.parse(raw);
  return Number.isFinite(parsed) ? parsed : null;
}
