import { useQuery } from "@tanstack/react-query";

import { useAccessToken, useCustomerId } from "@/core/security";
import { AUTH_CLINICS_QUERY_KEY, listClinics } from "@/core/session";

/**
 * Device-session clinic list. A 404 means an older API; callers keep the
 * local registry switchable when this query is not successful.
 */
export function useClinicsList() {
  const accessToken = useAccessToken();
  const customerId = useCustomerId();

  return useQuery({
    queryKey: [...AUTH_CLINICS_QUERY_KEY, customerId],
    queryFn: listClinics,
    enabled: Boolean(accessToken),
  });
}
