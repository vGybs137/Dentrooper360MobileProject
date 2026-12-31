import assert from "node:assert/strict";

import { addDays } from "./addDays";
import { addMonths } from "./addMonths";
import { addWeeks } from "./addWeeks";
import { daysInMonth } from "./daysInMonth";
import { parseDayKey } from "./parseDayKey";
import { startOfMonthDate } from "./startOfMonthDate";
import { startOfNextMonthDate } from "./startOfNextMonthDate";
import { toDayKey } from "./toDayKey";
import { weekStartDayKey } from "./weekStartDayKey";
import type { DayKey } from "./calendar.types";

assert.equal(daysInMonth({ year: 2024, month: 1 }), 29, "2024 is a leap year");
assert.equal(daysInMonth({ year: 2025, month: 1 }), 28, "2025 is not a leap year");
assert.equal(daysInMonth({ year: 2026, month: 1 }), 28);
assert.equal(daysInMonth({ year: 2000, month: 1 }), 29, "2000 is a leap year");
assert.equal(daysInMonth({ year: 1900, month: 1 }), 28, "1900 is not a leap year");
assert.equal(daysInMonth({ year: 2026, month: 0 }), 31);
assert.equal(daysInMonth({ year: 2026, month: 3 }), 30);

assert.equal(
  toDayKey(addDays(parseDayKey("2024-02-28" as DayKey), 1)),
  "2024-02-29",
);
assert.equal(
  toDayKey(addDays(parseDayKey("2024-02-29" as DayKey), 1)),
  "2024-03-01",
);
assert.equal(
  toDayKey(addDays(parseDayKey("2025-02-28" as DayKey), 1)),
  "2025-03-01",
);
assert.equal(
  toDayKey(addDays(parseDayKey("2026-12-31" as DayKey), 1)),
  "2027-01-01",
);
assert.equal(
  toDayKey(addDays(parseDayKey("2026-01-01" as DayKey), -1)),
  "2025-12-31",
);

assert.deepEqual(addMonths({ year: 2026, month: 0 }, -1), {
  year: 2025,
  month: 11,
});
assert.deepEqual(addMonths({ year: 2026, month: 11 }, 1), {
  year: 2027,
  month: 0,
});
assert.deepEqual(addMonths({ year: 2024, month: 0 }, 1), {
  year: 2024,
  month: 1,
});

assert.equal(
  startOfMonthDate({ year: 2024, month: 1 }).getDate(),
  1,
);
assert.equal(startOfMonthDate({ year: 2024, month: 1 }).getMonth(), 1);
assert.equal(
  toDayKey(startOfNextMonthDate({ year: 2024, month: 1 })),
  "2024-03-01",
);
assert.equal(
  toDayKey(startOfNextMonthDate({ year: 2026, month: 11 })),
  "2027-01-01",
);

assert.equal(addWeeks("2026-08-09" as DayKey, 1), "2026-08-16");
assert.equal(addWeeks("2026-08-09" as DayKey, -1), "2026-08-02");
assert.equal(addWeeks("2024-02-25" as DayKey, 1), "2024-03-03");

assert.equal(weekStartDayKey("2026-08-14" as DayKey, 0), "2026-08-09");
assert.equal(weekStartDayKey("2026-08-14" as DayKey, 1), "2026-08-10");
assert.equal(weekStartDayKey("2026-08-09" as DayKey, 0), "2026-08-09");
assert.equal(weekStartDayKey("2024-02-29" as DayKey, 0), "2024-02-25");
assert.equal(weekStartDayKey("2024-02-29" as DayKey, 1), "2024-02-26");

console.log("calendarDateMath.test.ts: all tests passed");
