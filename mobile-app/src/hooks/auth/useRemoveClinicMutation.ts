import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";

import {
  RemoveClinicError,
  removeClinic,
} from "@/core/session/removeClinic";
import { useAuthStore } from "@/stores";

export function removeClinicErrorMessage(error: unknown): string {
  if (error instanceof RemoveClinicError) {
    return error.message;
  }
  if (error instanceof Error && error.message) {
    return error.message;
  }
  return "Unable to remove this clinic from the device.";
}

export function useRemoveClinicMutation() {
  const queryClient = useQueryClient();
  const router = useRouter();

  return useMutation({
    mutationFn: (customerId: string) =>
      removeClinic(customerId, { queryClient }),
    onSuccess: async (result) => {
      if (result.switchedToCustomerId) {
        router.replace(
          `/(auth)/login?customerId=${encodeURIComponent(result.switchedToCustomerId)}` as Href,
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
