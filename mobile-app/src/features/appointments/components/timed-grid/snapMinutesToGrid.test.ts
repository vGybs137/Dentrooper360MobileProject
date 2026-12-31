import assert from "node:assert/strict";

import { TIMED_GRID_SLOT_SNAP_MINUTES } from "./timedGridSlot.constants";
import { snapMinutesToGrid } from "./snapMinutesToGrid";

assert.equal(
  TIMED_GRID_SLOT_SNAP_MINUTES,
  60,
  "current snap interval is 60 minutes (CAL-F-024); configurable snap is CAL-D-013",
);

assert.equal(snapMinutesToGrid(9 * 60, 6, 22), 9 * 60);
assert.equal(snapMinutesToGrid(9 * 60 + 1, 6, 22), 9 * 60);
assert.equal(snapMinutesToGrid(9 * 60 + 15, 6, 22), 9 * 60);
assert.equal(snapMinutesToGrid(9 * 60 + 30, 6, 22), 9 * 60);
assert.equal(snapMinutesToGrid(9 * 60 + 45, 6, 22), 9 * 60);
assert.equal(snapMinutesToGrid(9 * 60 + 59, 6, 22), 9 * 60);
assert.equal(snapMinutesToGrid(10 * 60, 6, 22), 10 * 60);

assert.equal(
  snapMinutesToGrid(5 * 60 + 10, 6, 22),
  6 * 60,
  "minutes before the working window clamp to window start",
);
assert.equal(
  snapMinutesToGrid(23 * 60, 6, 22),
  22 * 60,
  "late minutes clamp to window end minus the default duration",
);

assert.equal(snapMinutesToGrid(9 * 60 + 20, 6, 22, 15), 9 * 60 + 15);
assert.equal(snapMinutesToGrid(9 * 60 + 20, 6, 22, 30), 9 * 60);

console.log("snapMinutesToGrid.test.ts: all tests passed");
