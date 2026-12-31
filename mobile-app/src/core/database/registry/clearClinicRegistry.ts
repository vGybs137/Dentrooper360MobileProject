import { setItem } from "@/core/security";

import { CLINIC_REGISTRY_KEY } from "../clinicRegistry.constants";
import { withClinicRegistryLock } from "./withClinicRegistryLock";

export async function clearClinicRegistry(): Promise<void> {
  await withClinicRegistryLock(async () => {
    await setItem(CLINIC_REGISTRY_KEY, null);
  });
}
