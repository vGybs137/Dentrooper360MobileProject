import { useMutation } from "@tanstack/react-query";

import { hydrateAuthStore, useAuthStore } from "@/core/security";
import { login, restoreSavedSession } from "@/core/session";
import { getOrCreateDeviceId } from "@/core/security/pairing/deviceId";
import { t } from "@/localization";
import { ApiError } from "@/core/api/types";

export function useLoginMutation(customerId: string | null | undefined) {
  return useMutation({
    mutationFn: async (credentials: { username: string; password: string }) => {
      if (!customerId) {
        throw new ApiError(t("auth:login.error.pairRequired"), 400);
      }

      const deviceId = await getOrCreateDeviceId();

      await hydrateAuthStore();
      if (!useAuthStore.getState().accessToken) {
        try {
          await restoreSavedSession();
        } catch {
          // Timeout or server error. The stored refresh token stays put.
        }
      }

      return login({
        customerId,
        username: credentials.username,
        password: credentials.password,
        deviceId,
      });
    },
  });
}
