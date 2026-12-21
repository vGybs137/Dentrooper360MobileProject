import { getMultiClinicFlags } from "./multiClinicFlags";

export function isWarmLruDemoteEnabled(): boolean {
  const flags = getMultiClinicFlags();
  return flags.multiClinicRegistry && flags.warmLruDemote;
}
