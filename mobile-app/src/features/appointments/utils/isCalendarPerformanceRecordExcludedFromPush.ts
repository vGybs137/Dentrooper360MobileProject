/**
 * WatermelonDB push collects `_status` `created` and `updated`.
 * Local-only measurement rows are inserted as `synced` so they never enter the push set.
 */
export function isCalendarPerformanceRecordExcludedFromPush(
  status: string,
): boolean {
  return status === "synced";
}
