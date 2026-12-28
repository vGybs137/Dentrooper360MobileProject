import { httpClient } from "@/core/api";
import { AUTH_CLINICS_PATH, getOrCreateDeviceId } from "@/core/security";

import type { WireClinicsResponse } from "../authWire.types";
import { mapClinicsResponse } from "../mapClinicsResponse";
import type { ClinicsList } from "../types";

export async function listClinics(): Promise<ClinicsList> {
  const deviceId = await getOrCreateDeviceId();
  const response = await httpClient.get<WireClinicsResponse>(AUTH_CLINICS_PATH, {
    params: { device_id: deviceId },
    withProviderSession: true,
  });
  return mapClinicsResponse(response.data);
}
