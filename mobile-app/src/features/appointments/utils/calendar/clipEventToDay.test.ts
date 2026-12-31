import assert from "node:assert/strict";

import { addDays } from "./addDays";
import { clipEventToDay } from "./clipEventToDay";
import { MINUTES_PER_DAY } from "./timeGrid.constants";
import { parseDayKey } from "./parseDayKey";
import { toLocalDate } from "./toLocalDate";
import type { DayKey } from "./calendar.types";

assert.equal(
  Intl.DateTimeFormat().resolvedOptions().timeZone,
  "America/New_York",
  "DST characterization requires America/New_York",
);

function localMs(
  year: number,
  monthIndex: number,
  day: number,
  hour: number,
  minute = 0,
): number {
  return new Date(year, monthIndex, day, hour, minute, 0, 0).getTime();
}

function nextLocalMidnightMs(dayKey: DayKey): number {
  return toLocalDate(addDays(parseDayKey(dayKey), 1)).getTime();
}

function currentClipDayEndMs(dayKey: DayKey): number {
  const dayStartMs = toLocalDate(parseDayKey(dayKey)).getTime();
  return dayStartMs + MINUTES_PER_DAY * 60 * 1000;
}

{
  const clipped = clipEventToDay(
    localMs(2026, 7, 13, 9),
    localMs(2026, 7, 13, 10),
    "2026-08-14" as DayKey,
  );
  assert.equal(clipped, null, "event entirely on another day is omitted");
}

{
  const clipped = clipEventToDay(
    localMs(2026, 7, 14, 9, 15),
    localMs(2026, 7, 14, 10, 45),
    "2026-08-14" as DayKey,
  );
  assert.deepEqual(clipped, {
    startMinutes: 9 * 60 + 15,
    endMinutes: 10 * 60 + 45,
  });
}

{
  const clipped = clipEventToDay(
    localMs(2026, 7, 13, 23),
    localMs(2026, 7, 14, 1),
    "2026-08-14" as DayKey,
  );
  assert.deepEqual(
    clipped,
    { startMinutes: 0, endMinutes: 60 },
    "overnight continuation clips to the local day start",
  );
}

{
  const clipped = clipEventToDay(
    localMs(2026, 7, 14, 23),
    localMs(2026, 7, 15, 1),
    "2026-08-14" as DayKey,
  );
  assert.deepEqual(
    clipped,
    { startMinutes: 23 * 60, endMinutes: MINUTES_PER_DAY },
    "overnight start clips to the current 24-hour day end",
  );
}

{
  const startDay = clipEventToDay(
    localMs(2026, 7, 14, 22),
    localMs(2026, 7, 16, 8),
    "2026-08-14" as DayKey,
  );
  const midDay = clipEventToDay(
    localMs(2026, 7, 14, 22),
    localMs(2026, 7, 16, 8),
    "2026-08-15" as DayKey,
  );
  const endDay = clipEventToDay(
    localMs(2026, 7, 14, 22),
    localMs(2026, 7, 16, 8),
    "2026-08-16" as DayKey,
  );
  assert.deepEqual(startDay, {
    startMinutes: 22 * 60,
    endMinutes: MINUTES_PER_DAY,
  });
  assert.deepEqual(midDay, { startMinutes: 0, endMinutes: MINUTES_PER_DAY });
  assert.deepEqual(endDay, { startMinutes: 0, endMinutes: 8 * 60 });
}

{
  const touchingEnd = clipEventToDay(
    localMs(2026, 7, 13, 22),
    localMs(2026, 7, 14, 0),
    "2026-08-14" as DayKey,
  );
  assert.equal(
    touchingEnd,
    null,
    "half-open clip: an event ending at local midnight does not appear on the next day",
  );
}

{
  const leap = clipEventToDay(
    localMs(2024, 1, 29, 10),
    localMs(2024, 1, 29, 11),
    "2024-02-29" as DayKey,
  );
  assert.deepEqual(leap, { startMinutes: 10 * 60, endMinutes: 11 * 60 });
}

// Current day-end arithmetic uses N * 24h (CAL-F-008). This is a defect
// characterization, not the approved device-local midnight target (CAL-R-205).
{
  const springDay = "2026-03-08" as DayKey;
  const fallDay = "2026-11-01" as DayKey;
  assert.equal(
    nextLocalMidnightMs(springDay) -
      toLocalDate(parseDayKey(springDay)).getTime(),
    23 * 60 * 60 * 1000,
    "spring-forward local day is 23 hours in America/New_York",
  );
  assert.equal(
    nextLocalMidnightMs(fallDay) - toLocalDate(parseDayKey(fallDay)).getTime(),
    25 * 60 * 60 * 1000,
    "fall-back local day is 25 hours in America/New_York",
  );
  assert.notEqual(
    currentClipDayEndMs(springDay),
    nextLocalMidnightMs(springDay),
    "current clip end is not next local midnight on spring-forward",
  );
  assert.notEqual(
    currentClipDayEndMs(fallDay),
    nextLocalMidnightMs(fallDay),
    "current clip end is not next local midnight on fall-back",
  );

  const springLate = clipEventToDay(
    localMs(2026, 2, 8, 23, 30),
    localMs(2026, 2, 9, 0, 30),
    springDay,
  );
  assert.ok(springLate);
  assert.equal(
    springLate.startMinutes,
    22 * 60 + 30,
    "current clip converts elapsed milliseconds, so 23:30 on spring-forward is 1350 elapsed minutes",
  );
  assert.equal(
    springLate.endMinutes,
    23 * 60 + 30,
    "continuation onto the next civil day is measured from the DST day start",
  );
}

console.log("clipEventToDay.test.ts: all tests passed");
