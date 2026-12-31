import assert from "node:assert/strict";

import { addDays } from "./addDays";
import { parseDayKey } from "./parseDayKey";
import { startOfMonthDate } from "./startOfMonthDate";
import { startOfNextMonthDate } from "./startOfNextMonthDate";
import { toDayKey } from "./toDayKey";
import { toLocalDate } from "./toLocalDate";
import { WEEK_DAYS } from "./weekPager.constants";
import type { DayKey } from "./calendar.types";

assert.equal(
  Intl.DateTimeFormat().resolvedOptions().timeZone,
  "America/New_York",
  "DST characterization requires America/New_York",
);

function localDayLengthMs(dayKey: DayKey): number {
  const start = toLocalDate(parseDayKey(dayKey)).getTime();
  const next = toLocalDate(addDays(parseDayKey(dayKey), 1)).getTime();
  return next - start;
}

assert.equal(localDayLengthMs("2026-03-08" as DayKey), 23 * 60 * 60 * 1000);
assert.equal(localDayLengthMs("2026-11-01" as DayKey), 25 * 60 * 60 * 1000);
assert.equal(localDayLengthMs("2026-08-14" as DayKey), 24 * 60 * 60 * 1000);

assert.equal(
  toDayKey(addDays(parseDayKey("2026-03-08" as DayKey), 1)),
  "2026-03-09",
);
assert.equal(
  toDayKey(addDays(parseDayKey("2026-11-01" as DayKey), 1)),
  "2026-11-02",
);
assert.equal(
  toDayKey(toLocalDate(parseDayKey("2026-03-08" as DayKey))),
  "2026-03-08",
);

const marchStart = startOfMonthDate({ year: 2026, month: 2 }).getTime();
const aprilStart = startOfNextMonthDate({ year: 2026, month: 2 }).getTime();
assert.equal(toDayKey(new Date(marchStart)), "2026-03-01");
assert.equal(toDayKey(new Date(aprilStart)), "2026-04-01");
assert.equal(
  aprilStart - marchStart,
  (31 * 24 - 1) * 60 * 60 * 1000,
  "March 2026 spans the spring-forward hour, so month length is not 31 * 24h",
);

const springWeekStartMs = toLocalDate(
  parseDayKey("2026-03-08" as DayKey),
).getTime();
const currentWeekEndMs = springWeekStartMs + WEEK_DAYS * 24 * 60 * 60 * 1000;
const calendarWeekEndMs = toLocalDate(
  addDays(parseDayKey("2026-03-08" as DayKey), WEEK_DAYS),
).getTime();
assert.notEqual(
  currentWeekEndMs,
  calendarWeekEndMs,
  "current week query end uses N * 24h and misses the DST hour (CAL-F-008)",
);

const fallWeekStartMs = toLocalDate(
  parseDayKey("2026-11-01" as DayKey),
).getTime();
assert.notEqual(
  fallWeekStartMs + WEEK_DAYS * 24 * 60 * 60 * 1000,
  toLocalDate(addDays(parseDayKey("2026-11-01" as DayKey), WEEK_DAYS)).getTime(),
  "current week query end uses N * 24h on the fall-back week (CAL-F-008)",
);

const early = new Date(2026, 2, 8, 0, 30, 0, 0);
const late = new Date(2026, 2, 8, 23, 30, 0, 0);
assert.equal(toDayKey(early), "2026-03-08");
assert.equal(toDayKey(late), "2026-03-08");

console.log("calendarDstBoundaries.test.ts: all tests passed");
