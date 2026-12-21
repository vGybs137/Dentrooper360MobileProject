import { getMultiClinicFlags } from "./multiClinicFlags";

export function isSyncScopeProviderPanelEnabled(): boolean {
  return getMultiClinicFlags().syncScopeProviderPanel;
}
