import assert from "node:assert/strict";

import { CALENDAR_PERFORMANCE_SUBJECT_PREFIX } from "../constants/calendarPerformance.constants";
import type { DayKey } from "./calendar";

import { buildCalendarPerformanceFixture } from "./buildCalendarPerformanceFixture";

const ANCHOR = "2026-08-14" as DayKey;

function countsByDay(
  dataset: "sparse" | "typical" | "dense",
): Map<string, number> {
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
  }
  return counts;
}

const sparse = countsByDay("sparse");
assert.equal(sparse.size <= 14, true);
for (const count of sparse.values()) {
  assert.equal(count >= 1 && count <= 3, true);
}
assert.equal(
  buildCalendarPerformanceFixture("sparse", ANCHOR).length,
  buildCalendarPerformanceFixture("sparse", ANCHOR).length,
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

assert.deepEqual(
  buildCalendarPerformanceFixture("typical", ANCHOR).map((row) => row.subject),
  buildCalendarPerformanceFixture("typical", ANCHOR).map((row) => row.subject),
);

console.log("buildCalendarPerformanceFixture.test.ts: all tests passed");
