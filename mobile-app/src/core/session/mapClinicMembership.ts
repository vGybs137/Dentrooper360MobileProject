import { canonicalCustomerId } from "@/shared";

import type { WireClinicMembership } from "./authWire.types";
import type { ClinicMembership } from "./types";

export function mapClinicMembership(
  clinic: WireClinicMembership,
): ClinicMembership {
  return {
    customerId: canonicalCustomerId(clinic.customer_id) ?? clinic.customer_id,
    providerId: clinic.provider_id,
    clinicDisplayName: clinic.clinic_display_name,
    syncScope: clinic.sync_scope,
    scopeVersion: clinic.scope_version,
    roleName: clinic.role_name ?? null,
    isActive: clinic.is_active,
  };
}
