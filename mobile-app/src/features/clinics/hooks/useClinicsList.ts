import { useQuery } from "@tanstack/react-query";

import { listClinics } from "@/core/session";
import { queryKeys } from "@/constants/queryKeys";
import { useAccessToken, useCustomerId } from "@/stores";

/**
 * Device-session clinic list. A 404 means an older API; callers keep the
 * local registry switchable when this query is not successful.
 */
export function useClinicsList() {
  const accessToken = useAccessToken();
  const customerId = useCustomerId();

  return useQuery({
    queryKey: [...queryKeys.auth.clinics, customerId],
    queryFn: listClinics,
    enabled: Boolean(accessToken),
  });
}
