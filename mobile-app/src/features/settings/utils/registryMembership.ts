import type { ClinicRegistryEntry } from "@/core/database";

import type { ListedClinic } from "./listedClinic.types";

/** Placeholder membership for a locally paired clinic missing from GET /clinics. */
export function registryMembership(
  customerId: string,
  entry: ClinicRegistryEntry | undefined,
  isActive: boolean,
): ListedClinic {
  return {
    customerId,
    providerId: "",
    clinicDisplayName: null,
    syncScope: "",
    scopeVersion: 0,
    roleName: null,
    isActive,
    canMembershipSwitch: false,
    profileName: entry?.lastUserFullName ?? null,
  };
}
