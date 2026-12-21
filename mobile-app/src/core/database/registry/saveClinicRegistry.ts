import { setItem } from "@/core/security";

import { CLINIC_REGISTRY_KEY } from "../clinicRegistry.constants";
import type { ClinicRegistryState } from "./clinicRegistry.types";

export async function saveClinicRegistry(
  state: ClinicRegistryState,
): Promise<void> {
  await setItem(CLINIC_REGISTRY_KEY, JSON.stringify(state));
}
