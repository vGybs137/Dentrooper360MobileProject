import type { ClinicRegistryEntry } from "../clinicRegistryMerge";

export type { ClinicRegistryEntry } from "../clinicRegistryMerge";

export type ClinicRegistryState = {
  version: 1;
  /** Once true, the legacy `watermelon` file was claimed. P1-05 never claims it for a new operator. */
  legacyClaimed: boolean;
  activeCustomerId: string | null;
  activeOperatorId?: string | null;
  clinics: Record<string, ClinicRegistryEntry>;
};
