import assert from "node:assert/strict";

import { buildDayViewWindow } from "./buildDayViewWindow";
import { buildDayWindow } from "./buildDayWindow";
import { buildWeekWindow } from "./buildWeekWindow";
import { coerceDayViewDayKey } from "./coerceDayViewDayKey";
import { isSundayDayKey } from "./isSundayDayKey";
import { DAY_PAGER_RADIUS } from "./dayPager.constants";
import { WEEK_PAGER_RADIUS } from "./weekPager.constants";
import type { DayKey } from "./calendar.types";

assert.equal(isSundayDayKey("2026-08-09" as DayKey), true);
assert.equal(isSundayDayKey("2026-08-10" as DayKey), false);
assert.equal(isSundayDayKey("2024-02-25" as DayKey), true);

// Current day-view contract skips Sundays (CAL-F-034). Target includes Sundays (CAL-D-008).
assert.equal(coerceDayViewDayKey("2026-08-09" as DayKey), "2026-08-10");
assert.equal(coerceDayViewDayKey("2026-08-10" as DayKey), "2026-08-10");
assert.equal(coerceDayViewDayKey("2026-08-08" as DayKey), "2026-08-08");

const sundayCentered = buildDayViewWindow("2026-08-09" as DayKey);
assert.equal(sundayCentered.length, DAY_PAGER_RADIUS * 2 + 1);
assert.equal(sundayCentered[DAY_PAGER_RADIUS], "2026-08-10");
assert.equal(
  sundayCentered.some((dayKey) => isSundayDayKey(dayKey)),
  false,
  "day-view window currently contains no Sundays",
);
assert.equal(sundayCentered[DAY_PAGER_RADIUS - 1], "2026-08-08");
assert.equal(sundayCentered[DAY_PAGER_RADIUS + 1], "2026-08-11");

const mondayCentered = buildDayViewWindow("2026-08-10" as DayKey);
assert.deepEqual(mondayCentered, sundayCentered);
assert.equal(mondayCentered.includes("2026-08-09" as DayKey), false);

const saturdayIndex = mondayCentered.indexOf("2026-08-08" as DayKey);
assert.equal(mondayCentered[saturdayIndex + 1], "2026-08-10");

const inclusiveDayWindow = buildDayWindow("2026-08-09" as DayKey);
assert.equal(inclusiveDayWindow.length, DAY_PAGER_RADIUS * 2 + 1);
assert.equal(inclusiveDayWindow[DAY_PAGER_RADIUS], "2026-08-09");
assert.equal(inclusiveDayWindow.includes("2026-08-09" as DayKey), true);

const weekWindow = buildWeekWindow("2026-08-09" as DayKey);
assert.equal(weekWindow.length, WEEK_PAGER_RADIUS * 2 + 1);
assert.equal(weekWindow[WEEK_PAGER_RADIUS], "2026-08-09");
assert.equal(weekWindow[WEEK_PAGER_RADIUS - 1], "2026-08-02");
assert.equal(weekWindow[WEEK_PAGER_RADIUS + 1], "2026-08-16");
assert.equal(weekWindow.includes("2026-08-09" as DayKey), true);

const mondayWeekWindow = buildWeekWindow("2026-08-10" as DayKey);
assert.equal(mondayWeekWindow[WEEK_PAGER_RADIUS], "2026-08-10");

console.log("buildDayViewWindow.test.ts: all tests passed");
