import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";

import { hasActiveProviderSession, useAuthStore } from "@/core/security";
import { removeClinic } from "@/core/session";

export function useRemoveClinicMutation() {
  const queryClient = useQueryClient();
  const router = useRouter();

  return useMutation({
    mutationFn: (customerId: string) =>
      removeClinic(customerId, { queryClient }),
    onSuccess: async (result) => {
      if (result.switchedToCustomerId) {
        router.replace(
          (hasActiveProviderSession()
            ? "/(tabs)/schedule"
            : `/(auth)/login?customerId=${encodeURIComponent(result.switchedToCustomerId)}`) as Href,
        );
        return;
      }

      if (result.clearedActiveSession) {
        const customerId = useAuthStore.getState().customerId;
        router.replace(
          (customerId
            ? `/(auth)/login?customerId=${encodeURIComponent(customerId)}`
            : "/(auth)/onboarding") as Href,
        );
      }
    },
  });
}
