import { canonicalCustomerId } from "@/shared";

import type {
  ClinicRegistryEntry,
  ClinicRegistryState,
} from "./clinicRegistry.types";

/** All registry rows that belong to one clinic, including operator stores. */
export function registryEntriesForCustomer(
  state: ClinicRegistryState,
  customerId: string,
): [string, ClinicRegistryEntry][] {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return [];
  }

  return Object.entries(state.clinics).filter(
    ([, entry]) => canonicalCustomerId(entry.customerId) === id,
  );
}
