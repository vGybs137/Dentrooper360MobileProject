import assert from "node:assert/strict";

import { CALENDAR_PERFORMANCE_SUBJECT_PREFIX } from "../constants/calendarPerformance.constants";
import type { DayKey } from "./calendar";
import type { CalendarPerformanceDataset } from "./calendarPerformance.types";

import { buildCalendarPerformanceFixture } from "./buildCalendarPerformanceFixture";

const ANCHOR = "2026-08-14" as DayKey;

function countsByDay(dataset: CalendarPerformanceDataset): Map<string, number> {
  const counts = new Map<string, number>();
  for (const appointment of buildCalendarPerformanceFixture(dataset, ANCHOR)) {
    const dayKey = [
      appointment.startTime.getFullYear(),
      String(appointment.startTime.getMonth() + 1).padStart(2, "0"),
      String(appointment.startTime.getDate()).padStart(2, "0"),
    ].join("-");
    counts.set(dayKey, (counts.get(dayKey) ?? 0) + 1);
    assert.equal(
      appointment.subject.startsWith(
        `${CALENDAR_PERFORMANCE_SUBJECT_PREFIX} ${dataset} `,
      ),
      true,
    );
    assert.equal(appointment.endTime.getTime() > appointment.startTime.getTime(), true);
    assert.equal(appointment.fixtureKey.startsWith(`${dataset}:`), true);
  }
  return counts;
}

const sparse = countsByDay("sparse");
assert.equal(sparse.size <= 14, true);
for (const count of sparse.values()) {
  assert.equal(count >= 1 && count <= 3, true);
}
assert.deepEqual(
  buildCalendarPerformanceFixture("typical", ANCHOR).map((row) => row.fixtureKey),
  buildCalendarPerformanceFixture("typical", ANCHOR).map((row) => row.fixtureKey),
);

const typical = countsByDay("typical");
assert.equal(typical.size, 14);
for (const count of typical.values()) {
  assert.equal(count >= 12 && count <= 20, true);
}

const denseAppointments = buildCalendarPerformanceFixture("dense", ANCHOR);
const dense = countsByDay("dense");
assert.equal(dense.size, 14);
for (const count of dense.values()) {
  assert.equal(count >= 40, true);
}

const firstDenseDay = denseAppointments.filter((appointment) =>
  appointment.subject.includes("2026-08-14"),
);
const identicalStarts = firstDenseDay.filter(
  (appointment) =>
    appointment.startTime.getHours() === 9 &&
    appointment.startTime.getMinutes() === 0,
);
assert.equal(identicalStarts.length >= 8, true);

const overnight = buildCalendarPerformanceFixture("overnight", ANCHOR);
assert.equal(overnight.length, 14);
assert.equal(
  overnight[0].endTime.getTime() - overnight[0].startTime.getTime() >
    2 * 60 * 60 * 1000,
  true,
);

const multiDay = buildCalendarPerformanceFixture("multiDay", ANCHOR);
assert.equal(
  multiDay[0].endTime.getTime() - multiDay[0].startTime.getTime() >=
    2 * 24 * 60 * 60 * 1000,
  true,
);

const outOfHours = buildCalendarPerformanceFixture("outOfHours", ANCHOR);
assert.equal(outOfHours.length, 28);
assert.equal(outOfHours[0].startTime.getHours() < 6, true);

const dst = buildCalendarPerformanceFixture("dst", ANCHOR);
assert.equal(
  dst.some(
    (row) =>
      row.startTime.getHours() === 0 && row.startTime.getMinutes() === 30,
  ),
  true,
);
assert.equal(
  dst.some(
    (row) =>
      row.startTime.getHours() === 23 && row.startTime.getMinutes() === 30,
  ),
  true,
);

const largeHistory = buildCalendarPerformanceFixture("largeHistory", ANCHOR);
assert.equal(largeHistory.length > 14, true);

const campaign = buildCalendarPerformanceFixture("campaign", ANCHOR);
assert.equal(campaign.length > typical.size * 12, true);

const custom = buildCalendarPerformanceFixture("sparse", ANCHOR, { dayCount: 3 });
assert.equal(
  new Set(
    custom.map((row) => row.startTime.toDateString()),
  ).size <= 3,
  true,
);

console.log("buildCalendarPerformanceFixture.test.ts: all tests passed");
