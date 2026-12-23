import { canonicalCustomerId } from "@/shared";

import { loadClinicRegistry } from "./loadClinicRegistry";

export async function isClinicWarm(customerId: string): Promise<boolean> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return false;
  }

  const state = await loadClinicRegistry();
  return state.clinics[id]?.isWarm === true;
}
