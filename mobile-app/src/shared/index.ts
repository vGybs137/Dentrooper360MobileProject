export { cn } from "./utils/cn";
export { withOpacity } from "./utils/color";
export { generateGuid } from "./utils/guid";
export { useStableSafeAreaInsets } from "./hooks/useStableSafeAreaInsets";
export { useLatestRef } from "./hooks/useLatestRef";
export { stableSafeAreaInsets } from "./utils/stableSafeAreaInsets";
export {
  splitTextBySearchQuery,
  type SearchTextPart,
} from "./utils/searchHighlight";
export { canonicalCustomerId } from "./utils/canonicalCustomerId";
export { canonicalOperatorId } from "./utils/canonicalOperatorId";
export { sameCustomerId } from "./utils/sameCustomerId";
export { initialsFromPatientName } from "./utils/initialsFromPatientName";
export { colorFromPatientInitials } from "./utils/colorFromPatientInitials";
export { patientInitialsColorsFromName } from "./utils/patientInitialsColorsFromName";
export type { PatientInitialsColors } from "./utils/patientInitials.types";
export {
  findClosestDayGroupIndex,
  type DayKeyedGroup,
} from "./utils/findClosestDayGroupIndex";
export { groupByDayKey } from "./utils/groupByDayKey";
export { parseRouteFlag } from "./utils/parseRouteFlag";
export { isIntroFromSplash } from "./utils/isIntroFromSplash";
export { isFromOnboarding } from "./utils/isFromOnboarding";
export { BOTTOM_TAB_INSET } from "./constants/navigationLayout.constants";
export { getWebTabBarInset } from "./utils/getWebTabBarInset";
export {
  getMultiClinicFlags,
  setMultiClinicFlagsForTests,
  type MultiClinicFlags,
} from "./config/multiClinicFlags";
export { isClinicSwitchEnabled } from "./config/isClinicSwitchEnabled";
export { isSyncScopeProviderPanelEnabled } from "./config/isSyncScopeProviderPanelEnabled";
export { isWarmLruDemoteEnabled } from "./config/isWarmLruDemoteEnabled";
