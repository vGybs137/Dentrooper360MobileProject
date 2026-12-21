import { canonicalCustomerId } from "@/shared";

import type { WireClinicsResponse } from "./authWire.types";
import { mapClinicMembership } from "./mapClinicMembership";
import type { ClinicsList } from "./types";

export function mapClinicsResponse(response: WireClinicsResponse): ClinicsList {
  return {
    activeCustomerId:
      canonicalCustomerId(response.active_customer_id) ??
      response.active_customer_id,
    clinics: response.clinics.map(mapClinicMembership),
  };
}
