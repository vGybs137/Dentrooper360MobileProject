/**
 * CAL-T-003 tooling is available in development, or in a release-like build
 * compiled with `EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE`.
 * Overlay visibility remains a separate explicit tester action.
 */
export function isCalendarPerformanceBaselineEnabled(
  envValue: string | undefined = process.env
    .EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE,
  isDev: boolean = typeof __DEV__ !== "undefined" && __DEV__,
): boolean {
  if (envValue != null && envValue.trim() !== "") {
    const normalized = envValue.trim().toLowerCase();
    if (["1", "true", "yes", "on"].includes(normalized)) {
      return true;
    }
    if (["0", "false", "no", "off"].includes(normalized)) {
      return false;
    }
  }

  return isDev;
}
