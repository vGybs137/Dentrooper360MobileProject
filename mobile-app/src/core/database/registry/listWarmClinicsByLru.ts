import { sortClinicsByLru } from "../clinicLru";
import type { ClinicRegistryEntry } from "./clinicRegistry.types";
import { loadClinicRegistry } from "./loadClinicRegistry";

/** Warm clinics oldest-first (LRU victims). Null lastOpenedAt sorts first. */
export async function listWarmClinicsByLru(): Promise<ClinicRegistryEntry[]> {
  const state = await loadClinicRegistry();
  return sortClinicsByLru(
    Object.values(state.clinics).filter(
      (entry) => entry.isWarm && Boolean(entry.operatorId),
    ),
  );
}
