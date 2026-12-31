import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { assertOperatorClinicDbName } from "../assertOperatorClinicDbName";
import { clinicDbNameForOperator } from "../clinicDbNames";
import { operatorStoreKey } from "../operatorStoreKey";
import type { ClinicRegistryEntry } from "./clinicRegistry.types";
import { mutateClinicRegistry } from "./mutateClinicRegistry";

/**
 * Returns the registry row for a clinic.
 * With an operator id, this is the operator-scoped clinical store.
 * Without an operator, this is pairing metadata only and never claims a
 * clinic-wide or legacy WatermelonDB file.
 */
export async function getOrCreateClinicRegistryEntry(
  customerId: string,
  operatorId?: string | null,
): Promise<ClinicRegistryEntry> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    throw new Error("customerId is required to register a clinic database.");
  }

  const resolvedOperatorId = canonicalOperatorId(operatorId);

  return mutateClinicRegistry((state) => {
    if (!resolvedOperatorId) {
      const existing = state.clinics[id];
      if (existing) {
        return existing;
      }

      const pairingEntry: ClinicRegistryEntry = {
        customerId: id,
        operatorId: null,
        dbName: "",
        isWarm: false,
        lastOpenedAt: null,
        lastSuccessfulSyncAt: null,
        syncScope: null,
        scopeVersion: null,
        lastUserFullName: null,
        lastUserEmail: null,
      };
      state.clinics[id] = pairingEntry;
      return pairingEntry;
    }

    const storeKey = operatorStoreKey(id, resolvedOperatorId);
    if (!storeKey) {
      throw new Error("operatorId is required to register a clinical database.");
    }

    const existing = state.clinics[storeKey];
    if (existing) {
      assertOperatorClinicDbName(id, resolvedOperatorId, existing.dbName);
      if (existing.operatorId !== resolvedOperatorId) {
        throw new Error(
          "Refusing to use a clinical database that is not bound to the signed-in operator.",
        );
      }
      return existing;
    }

    const entry: ClinicRegistryEntry = {
      customerId: id,
      operatorId: resolvedOperatorId,
      dbName: clinicDbNameForOperator(id, resolvedOperatorId),
      isWarm: true,
      lastOpenedAt: null,
      lastSuccessfulSyncAt: null,
      syncScope: null,
      scopeVersion: null,
      lastUserFullName: null,
      lastUserEmail: null,
    };

    state.clinics[storeKey] = entry;
    return entry;
  });
}
