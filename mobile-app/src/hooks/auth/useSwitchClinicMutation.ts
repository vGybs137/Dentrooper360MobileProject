import { useMutation, useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";

import { queryKeys } from "@/constants/queryKeys";
import { t } from "@/localization";
import { ClinicSwitchError, switchClinic } from "@/core/session/switchClinic";
import { ApiError } from "@/core/api/types";

export function useSwitchClinicMutation() {
  const queryClient = useQueryClient();
  const router = useRouter();

  return useMutation({
    mutationFn: (targetCustomerId: string) =>
      switchClinic({ targetCustomerId, queryClient }),
    onSuccess: async (_result, targetCustomerId) => {
      await queryClient.invalidateQueries({ queryKey: queryKeys.auth.clinics });
      router.replace(
        `/(auth)/login?customerId=${encodeURIComponent(targetCustomerId)}` as Href,
      );
    },
  });
}

export function switchClinicErrorMessage(error: unknown): string {
  if (error instanceof ClinicSwitchError) {
    return error.message;
  }
  if (error instanceof ApiError) {
    return error.message;
  }
  if (error instanceof Error && error.message.trim()) {
    return error.message;
  }
  return t("settings:clinics.switchErrorGeneric");
}
