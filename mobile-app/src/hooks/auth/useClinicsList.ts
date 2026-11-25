import { useQuery } from "@tanstack/react-query";

import { listClinics } from "@/api";
import { queryKeys } from "@/constants/queryKeys";

/**
 * Clinic list still resolves a provider from the JWT subject.
 * The device session's subject is the customer, so this query stays off
 * and settings use the local clinic registry instead.
 */
export function useClinicsList() {
  return useQuery({
    queryKey: queryKeys.auth.clinics,
    queryFn: listClinics,
    enabled: false,
  });
}
