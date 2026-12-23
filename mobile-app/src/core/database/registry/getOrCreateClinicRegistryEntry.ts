import { canonicalCustomerId } from "@/shared";

import { clinicDbNameForCustomer } from "../clinicDbNames";
import { LEGACY_CLINIC_DB_NAME } from "../clinicDbNames.constants";
import type { ClinicRegistryEntry } from "./clinicRegistry.types";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";

/**
 * Returns the registry row for a clinic, creating one if needed.
 * The first clinic on a device claims the legacy `watermelon` DB name so
 * upgrades keep local data without a file copy. Later clinics get `clinic_*`.
 */
export async function getOrCreateClinicRegistryEntry(
  customerId: string,
): Promise<ClinicRegistryEntry> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    throw new Error("customerId is required to register a clinic database.");
  }

  const state = await loadClinicRegistry();
  const existing = state.clinics[id];
  if (existing) {
    return existing;
  }

  const claimLegacy = !state.legacyClaimed;
  const entry: ClinicRegistryEntry = {
    customerId: id,
    dbName: claimLegacy ? LEGACY_CLINIC_DB_NAME : clinicDbNameForCustomer(id),
    isWarm: true,
    lastOpenedAt: null,
    lastSuccessfulSyncAt: null,
    syncScope: null,
    scopeVersion: null,
    lastUserFullName: null,
    lastUserEmail: null,
  };

  state.clinics[id] = entry;
  if (claimLegacy) {
    state.legacyClaimed = true;
  }

  await saveClinicRegistry(state);
  return entry;
}
