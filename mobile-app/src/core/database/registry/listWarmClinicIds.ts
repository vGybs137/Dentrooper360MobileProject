import { loadClinicRegistry } from "./loadClinicRegistry";
import { operatorStoreKey } from "../operatorStoreKey";

export async function listWarmClinicIds(): Promise<string[]> {
  const state = await loadClinicRegistry();
  return Object.values(state.clinics)
    .filter((entry) => entry.isWarm && entry.operatorId)
    .map(
      (entry) =>
        operatorStoreKey(entry.customerId, entry.operatorId) ?? entry.customerId,
    );
}
