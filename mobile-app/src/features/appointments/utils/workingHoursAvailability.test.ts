import assert from "node:assert/strict";

import { findFirstFreeSlotMinutes } from "../availability/findFirstFreeSlotMinutes";
import { clipEventToWorkingWindow } from "./calendar/clipEventToWorkingWindow";
import { isMinuteInWorkingWindow } from "./calendar/isMinuteInWorkingWindow";
import { workingWindowMinutes } from "./calendar/workingWindowMinutes";
import { computeDayFreeIntervals } from "./computeDayFreeIntervals";
import { hoursForWeekday } from "./hoursForWeekday";
import { DEFAULT_SCHEDULE_HOUR_RANGE } from "./scheduleHours.constants";
import { scheduleHoursEnvelope } from "./scheduleHoursEnvelope";
import { selectionOutsideWorkingHours } from "./selectionOutsideWorkingHours";
import { selectionOverlapsBusyIntervals } from "./selectionOverlapsBusyIntervals";

assert.deepEqual(workingWindowMinutes(6, 22), {
  startMinutes: 6 * 60,
  endMinutes: 23 * 60,
});
assert.deepEqual(workingWindowMinutes(-1, 30), {
  startMinutes: 0,
  endMinutes: 24 * 60,
});

assert.equal(isMinuteInWorkingWindow(6 * 60, 6, 22), true);
assert.equal(isMinuteInWorkingWindow(23 * 60 - 1, 6, 22), true);
assert.equal(isMinuteInWorkingWindow(23 * 60, 6, 22), false);
assert.equal(isMinuteInWorkingWindow(6 * 60 - 1, 6, 22), false);

assert.deepEqual(clipEventToWorkingWindow(5 * 60, 7 * 60, 6, 22), {
  startMinutes: 6 * 60,
  endMinutes: 7 * 60,
});
assert.equal(clipEventToWorkingWindow(4 * 60, 5 * 60, 6, 22), null);
assert.equal(clipEventToWorkingWindow(23 * 60, 23 * 60 + 30, 6, 22), null);

assert.deepEqual(
  hoursForWeekday({}, 1, false),
  DEFAULT_SCHEDULE_HOUR_RANGE,
);
assert.equal(
  hoursForWeekday({ 1: { startHour: 8, endHour: 16 } }, 0, true),
  null,
  "configured maps treat missing weekdays as closed",
);
assert.deepEqual(hoursForWeekday({ 1: { startHour: 8, endHour: 16 } }, 1, true), {
  startHour: 8,
  endHour: 16,
});

assert.deepEqual(scheduleHoursEnvelope({}), DEFAULT_SCHEDULE_HOUR_RANGE);
assert.deepEqual(
  scheduleHoursEnvelope({
    1: { startHour: 8, endHour: 12 },
    2: { startHour: 9, endHour: 18 },
  }),
  { startHour: 8, endHour: 18 },
);

const dayStartMs = new Date(2026, 7, 14, 0, 0, 0, 0).getTime();
const morningBusy = {
  startTime: new Date(2026, 7, 14, 9, 0, 0, 0).getTime(),
  endTime: new Date(2026, 7, 14, 10, 0, 0, 0).getTime(),
};
const overlappingBusy = {
  startTime: new Date(2026, 7, 14, 9, 30, 0, 0).getTime(),
  endTime: new Date(2026, 7, 14, 11, 0, 0, 0).getTime(),
};

assert.deepEqual(computeDayFreeIntervals([], 9, 12, dayStartMs), [
  { startMinutes: 9 * 60, endMinutes: 13 * 60 },
]);
assert.deepEqual(computeDayFreeIntervals([morningBusy], 9, 12, dayStartMs), [
  { startMinutes: 10 * 60, endMinutes: 13 * 60 },
]);
assert.deepEqual(
  computeDayFreeIntervals([morningBusy, overlappingBusy], 9, 12, dayStartMs),
  [{ startMinutes: 11 * 60, endMinutes: 13 * 60 }],
);

const nine = new Date(2026, 7, 14, 9, 0, 0, 0).getTime();
const ten = new Date(2026, 7, 14, 10, 0, 0, 0).getTime();
const five = new Date(2026, 7, 14, 5, 0, 0, 0).getTime();
const six = new Date(2026, 7, 14, 6, 0, 0, 0).getTime();

assert.equal(
  selectionOutsideWorkingHours(nine, ten, dayStartMs, {
    startHour: 6,
    endHour: 22,
  }),
  false,
);
assert.equal(
  selectionOutsideWorkingHours(five, six, dayStartMs, {
    startHour: 6,
    endHour: 22,
  }),
  true,
);
assert.equal(selectionOutsideWorkingHours(nine, ten, dayStartMs, null), true);
assert.equal(
  selectionOutsideWorkingHours(ten, nine, dayStartMs, {
    startHour: 6,
    endHour: 22,
  }),
  false,
  "invalid intervals currently return false from the hours predicate",
);

assert.equal(
  selectionOverlapsBusyIntervals(nine, ten, [morningBusy]),
  true,
  "provider overlap is detected; current form policy warns and still allows save",
);
assert.equal(
  selectionOverlapsBusyIntervals(ten, ten + 30 * 60_000, [morningBusy]),
  false,
  "touching ends do not count as overlap",
);
assert.equal(selectionOverlapsBusyIntervals(ten, nine, [morningBusy]), false);

assert.equal(
  findFirstFreeSlotMinutes([], 9, 12, 30, dayStartMs),
  9 * 60,
);
assert.equal(
  findFirstFreeSlotMinutes([morningBusy], 9, 12, 30, dayStartMs),
  10 * 60,
);

console.log("workingHoursAvailability.test.ts: all tests passed");
