import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const featureRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

function readFeatureFile(relativePath: string): string {
  return fs.readFileSync(path.join(featureRoot, relativePath), "utf8");
}

const weekCalendar = readFeatureFile("components/week-view/WeekCalendar.tsx");
assert.match(
  weekCalendar,
  /useVisibleWeek\(weekStartsOn\)/,
  "week view currently initializes without the shared selected day (CAL-F-021)",
);
assert.doesNotMatch(weekCalendar, /useVisibleWeek\(weekStartsOn,\s*selectedDayKey\)/);

const dayCalendar = readFeatureFile("components/day-view/DayCalendar.tsx");
assert.match(dayCalendar, /onPageSelected\(event\)/);
assert.match(
  dayCalendar,
  /selectCalendarDay\(coerceDayViewDayKey\(nextDayKey\)\)/,
  "day shell currently writes selection from the raw page event (CAL-F-022)",
);

const overflowChip = readFeatureFile(
  "components/timed-grid/TimedGridOverflowChip.tsx",
);
assert.match(overflowChip, /accessibilityLabel=\{t\("a11y:moreOverlapping"/);
assert.doesNotMatch(
  overflowChip,
  /onPress=/,
  "overflow +N is currently not pressable (CAL-F-023)",
);

const coerce = readFeatureFile("utils/calendar/coerceDayViewDayKey.ts");
assert.match(coerce, /If `dayKey` is Sunday, return the following Monday/);

const useVisibleDay = readFeatureFile("hooks/useVisibleDay.ts");
assert.match(useVisibleDay, /if \(daysRef\.current\.includes\(coerced\)\)/);
assert.match(useVisibleDay, /shouldIgnoreStalePagerSelection/);

const scheduleViews = readFeatureFile("screens/ScheduleCalendarViews.tsx");
assert.match(scheduleViews, /opacity: visible \? 1 : 0/);

console.log("legacyCalendarSourceDefects.test.ts: all tests passed");
