import { setItem } from "@/core/security";

import { CLINIC_REGISTRY_KEY } from "../clinicRegistry.constants";

export async function clearClinicRegistry(): Promise<void> {
  await setItem(CLINIC_REGISTRY_KEY, null);
}
