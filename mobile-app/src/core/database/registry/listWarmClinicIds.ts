import { loadClinicRegistry } from "./loadClinicRegistry";

export async function listWarmClinicIds(): Promise<string[]> {
  const state = await loadClinicRegistry();
  return Object.values(state.clinics)
    .filter((entry) => entry.isWarm)
    .map((entry) => entry.customerId);
}
