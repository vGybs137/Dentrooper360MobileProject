import { lookupClinicRegistryEntry } from "./lookupClinicRegistryEntry";

export async function isClinicWarm(customerId: string): Promise<boolean> {
  const entry = await lookupClinicRegistryEntry(customerId);
  return entry?.isWarm === true && Boolean(entry.operatorId);
}
