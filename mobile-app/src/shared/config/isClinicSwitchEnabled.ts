import { getMultiClinicFlags } from "./multiClinicFlags";

export function isClinicSwitchEnabled(): boolean {
  const flags = getMultiClinicFlags();
  return flags.multiClinicRegistry && flags.multiClinicSwitchUi;
}
