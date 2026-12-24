import { useMutation } from "@tanstack/react-query";

import { ApiError } from "@/core/api";
import { getOrCreateDeviceId } from "@/core/security";
import { ensureClinicDeviceSession, login } from "@/core/session";
import { t } from "@/localization";

export function useLoginMutation(customerId: string | null | undefined) {
  return useMutation({
    mutationFn: async (credentials: { username: string; password: string }) => {
      if (!customerId) {
        throw new ApiError(t("auth:login.error.pairRequired"), 400);
      }

      const deviceId = await getOrCreateDeviceId();
      await ensureClinicDeviceSession(customerId);

      return login({
        customerId,
        username: credentials.username,
        password: credentials.password,
        deviceId,
      });
    },
  });
}
