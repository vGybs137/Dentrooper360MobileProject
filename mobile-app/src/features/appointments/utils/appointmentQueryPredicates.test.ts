import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

import { resolveAppointmentSearchTimeRange } from "./resolveAppointmentSearchTimeRange";
import type { DayKey } from "./calendar";

const featureRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

function readFeatureFile(relativePath: string): string {
  return fs.readFileSync(path.join(featureRoot, relativePath), "utf8");
}

function currentStartOnlyPredicate(
  startMs: number,
  rangeStartMs: number,
  rangeEndMs: number,
): boolean {
  return startMs >= rangeStartMs && startMs < rangeEndMs;
}

const dayStart = new Date(2026, 7, 14, 0, 0, 0, 0).getTime();
const dayEnd = new Date(2026, 7, 15, 0, 0, 0, 0).getTime();
const overnightStart = new Date(2026, 7, 13, 23, 0, 0, 0).getTime();
const overnightEnd = new Date(2026, 7, 14, 1, 0, 0, 0).getTime();
const sameDayStart = new Date(2026, 7, 14, 9, 0, 0, 0).getTime();

assert.equal(
  currentStartOnlyPredicate(sameDayStart, dayStart, dayEnd),
  true,
);
assert.equal(
  currentStartOnlyPredicate(overnightStart, dayStart, dayEnd),
  false,
  "current start-only window queries omit overnight continuations (CAL-F-007)",
);
assert.equal(overnightEnd > dayStart, true);

const queryFiles = [
  "hooks/useWeekAppointmentsCache.ts",
  "hooks/useMonthAppointmentsCache.ts",
  "hooks/useDayFreeHours.ts",
  "hooks/useAppointmentSearch.ts",
  "services/prefetchScheduleAppointments.ts",
  "quick-add/createMonthQuickAddAppointment.ts",
];

for (const relativePath of queryFiles) {
  const source = readFeatureFile(relativePath);
  assert.match(
    source,
    /Q\.where\("start_time", Q\.gte\(/,
    `${relativePath} currently filters by start_time lower bound`,
  );
  assert.match(
    source,
    /Q\.where\("start_time", Q\.lt\(/,
    `${relativePath} currently filters by start_time upper bound`,
  );
  assert.doesNotMatch(
    source,
    /Q\.where\("end_time"/,
    `${relativePath} currently has no end_time overlap predicate`,
  );
}

const weekCache = readFeatureFile("hooks/useWeekAppointmentsCache.ts");
assert.match(weekCache, /Q\.where\("provider_id", providerId\)/);
assert.match(
  weekCache,
  /weekStartMs \+ WEEK_DAYS \* 24 \* 60 \* 60 \* 1000/,
);

const monthCache = readFeatureFile("hooks/useMonthAppointmentsCache.ts");
assert.match(monthCache, /startOfMonthDate\(yearMonth\)\.getTime\(\)/);
assert.match(monthCache, /startOfNextMonthDate\(yearMonth\)\.getTime\(\)/);

const today = new Date(2026, 7, 14, 15, 0, 0, 0);
const nextWeek = resolveAppointmentSearchTimeRange("next_week", today);
assert.ok(nextWeek);
assert.equal(nextWeek.startMs, new Date(2026, 7, 14, 0, 0, 0, 0).getTime());
assert.equal(nextWeek.endMs, new Date(2026, 7, 21, 0, 0, 0, 0).getTime());

const custom = resolveAppointmentSearchTimeRange("custom", today, {
  startDayKey: "2026-08-16" as DayKey,
  endDayKey: "2026-08-14" as DayKey,
});
assert.ok(custom);
assert.equal(custom.startMs, new Date(2026, 7, 14, 0, 0, 0, 0).getTime());
assert.equal(custom.endMs, new Date(2026, 7, 17, 0, 0, 0, 0).getTime());

assert.equal(resolveAppointmentSearchTimeRange("all", today), null);

console.log("appointmentQueryPredicates.test.ts: all tests passed");
