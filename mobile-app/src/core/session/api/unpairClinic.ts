import { httpClient } from "@/core/api";
import { AUTH_UNPAIR_CLINIC_PATH } from "@/core/security";

import { toUnpairClinicPayload } from "../toUnpairClinicPayload";
import type { UnpairClinicRequest } from "../types";

export async function unpairClinic(
  request: UnpairClinicRequest,
  accessToken?: string | null,
): Promise<void> {
  if (accessToken) {
    await httpClient.post(
      AUTH_UNPAIR_CLINIC_PATH,
      toUnpairClinicPayload(request),
      {
        skipAuth: true,
        headers: { Authorization: `Bearer ${accessToken}` },
      },
    );
    return;
  }

  await httpClient.post(
    AUTH_UNPAIR_CLINIC_PATH,
    toUnpairClinicPayload(request),
  );
}
