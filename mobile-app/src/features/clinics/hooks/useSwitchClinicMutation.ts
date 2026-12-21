import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";

import { AUTH_CLINICS_QUERY_KEY, switchClinic } from "@/core/session";

export function useSwitchClinicMutation() {
  const queryClient = useQueryClient();
  const router = useRouter();

  return useMutation({
    mutationFn: (targetCustomerId: string) =>
      switchClinic({ targetCustomerId, queryClient }),
    onSuccess: async (_result, targetCustomerId) => {
      await queryClient.invalidateQueries({ queryKey: AUTH_CLINICS_QUERY_KEY });
      router.replace(
        `/(auth)/login?customerId=${encodeURIComponent(targetCustomerId)}` as Href,
      );
    },
  });
}
