import type { ClinicRegistryState } from "./clinicRegistry.types";
import { loadClinicRegistry } from "./loadClinicRegistry";
import { saveClinicRegistry } from "./saveClinicRegistry";
import { withClinicRegistryLock } from "./withClinicRegistryLock";

/**
 * Loads, mutates and persists the clinic registry under a process-local lock.
 */
export async function mutateClinicRegistry<T>(
  mutate: (state: ClinicRegistryState) => T | Promise<T>,
): Promise<T> {
  return withClinicRegistryLock(async () => {
    const state = await loadClinicRegistry();
    const result = await mutate(state);
    await saveClinicRegistry(state);
    return result;
  });
}
