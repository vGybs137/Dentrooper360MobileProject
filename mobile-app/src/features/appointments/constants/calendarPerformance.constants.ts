/** Prefix for CAL-T-003 synthetic appointment subjects. Display only; never used for deletion. */
export const CALENDAR_PERFORMANCE_SUBJECT_PREFIX = "CAL-T-003";

/** Inclusive fixture window used by sparse, typical, and dense datasets. */
export const CALENDAR_PERFORMANCE_FIXTURE_DAY_COUNT = 14;

/** Large-history window from Document 06 section 3. */
export const CALENDAR_PERFORMANCE_LARGE_HISTORY_DAY_COUNT = 730;

/** JS frame budget used only by the measurement probe, in milliseconds. */
export const CALENDAR_PERFORMANCE_JS_FRAME_BUDGET_MS = 16.67;

/** Overlay statistics publish interval. Frame gaps are aggregated outside React. */
export const CALENDAR_PERFORMANCE_STATS_PUBLISH_MS = 1000;

/** Default timed-grid start hour used by out-of-hours fixtures. */
export const CALENDAR_PERFORMANCE_GRID_START_HOUR = 6;

/** Default timed-grid end hour used by out-of-hours fixtures. */
export const CALENDAR_PERFORMANCE_GRID_END_HOUR = 22;

/** Build-time flag that enables CAL-T-003 tooling in release-like measurement builds. */
export const CALENDAR_PERFORMANCE_BASELINE_ENV =
  "EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE";
