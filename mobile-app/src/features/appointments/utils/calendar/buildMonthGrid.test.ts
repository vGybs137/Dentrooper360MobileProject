import assert from "node:assert/strict";

import { buildMonthGrid } from "./buildMonthGrid";
import { buildWeekCells } from "./buildWeekCells";
import { focusMonthForWeek } from "./focusMonthForWeek";
import { MONTH_GRID_CELL_COUNT } from "./monthGrid.constants";
import type { DayKey } from "./calendar.types";

const leapFebruary = buildMonthGrid(
  { year: 2024, month: 1 },
  { weekStartsOn: 0, today: { year: 2024, month: 1, day: 29 } },
);
assert.equal(leapFebruary.cells.length, MONTH_GRID_CELL_COUNT);
assert.equal(leapFebruary.monthKey, "2024-02");
assert.equal(
  leapFebruary.cells.some((cell) => cell.dayKey === "2024-02-29"),
  true,
);
assert.equal(
  leapFebruary.cells.find((cell) => cell.dayKey === "2024-02-29")?.isToday,
  true,
);
assert.equal(
  leapFebruary.cells.filter((cell) => cell.inCurrentMonth).length,
  29,
);

const nonLeapFebruary = buildMonthGrid(
  { year: 2025, month: 1 },
  { weekStartsOn: 0, today: { year: 2025, month: 0, day: 1 } },
);
assert.equal(
  nonLeapFebruary.cells.some((cell) => cell.dayKey === "2025-02-29"),
  false,
);
assert.equal(
  nonLeapFebruary.cells.filter((cell) => cell.inCurrentMonth).length,
  28,
);

const sundayStart = buildMonthGrid(
  { year: 2026, month: 7 },
  { weekStartsOn: 0, today: { year: 2026, month: 7, day: 14 } },
);
assert.equal(sundayStart.cells[0]?.dayKey, "2026-07-26");
assert.equal(sundayStart.cells[0]?.inCurrentMonth, false);

const mondayStart = buildMonthGrid(
  { year: 2026, month: 7 },
  { weekStartsOn: 1, today: { year: 2026, month: 7, day: 14 } },
);
assert.equal(mondayStart.cells[0]?.dayKey, "2026-07-27");
assert.notEqual(mondayStart.cells[0]?.dayKey, sundayStart.cells[0]?.dayKey);

const dstMarch = buildMonthGrid(
  { year: 2026, month: 2 },
  { weekStartsOn: 0, today: { year: 2026, month: 2, day: 8 } },
);
assert.equal(
  dstMarch.cells.some((cell) => cell.dayKey === "2026-03-08" && cell.isToday),
  true,
);
assert.equal(
  dstMarch.cells.filter((cell) => cell.inCurrentMonth).length,
  31,
);

const weekCells = buildWeekCells("2026-08-09" as DayKey, { year: 2026, month: 7 }, {
  today: { year: 2026, month: 7, day: 14 },
});
assert.equal(weekCells.length, 7);
assert.equal(weekCells[0]?.dayKey, "2026-08-09");
assert.equal(weekCells[5]?.dayKey, "2026-08-14");
assert.equal(weekCells[5]?.isToday, true);
assert.equal(weekCells[6]?.dayKey, "2026-08-15");

assert.deepEqual(focusMonthForWeek("2026-07-26" as DayKey), {
  year: 2026,
  month: 6,
});
assert.deepEqual(focusMonthForWeek("2026-08-30" as DayKey), {
  year: 2026,
  month: 8,
});

console.log("buildMonthGrid.test.ts: all tests passed");
