import type { ClinicRegistryEntry } from "../clinicRegistryMerge";

export type { ClinicRegistryEntry } from "../clinicRegistryMerge";

export type ClinicRegistryState = {
  version: 1;
  /** Once true, the legacy `watermelon` file has been claimed by a customerId. */
  legacyClaimed: boolean;
  activeCustomerId: string | null;
  clinics: Record<string, ClinicRegistryEntry>;
};
