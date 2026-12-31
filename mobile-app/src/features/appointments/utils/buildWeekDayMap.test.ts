import assert from "node:assert/strict";

import type { Appointment } from "@/core/database";

import { buildWeekDayMap } from "./buildWeekDayMap";
import type { AppointmentTypeLookup } from "./scheduleAppointmentPreview.types";
import type { DayKey } from "./calendar";

function appointment(partial: {
  id: string;
  start: Date;
  end: Date;
}): Appointment {
  return {
    id: partial.id,
    startTime: partial.start,
    endTime: partial.end,
    subject: partial.id,
    type: { id: null },
  } as unknown as Appointment;
}

const types: AppointmentTypeLookup = new Map();
const morning = appointment({
  id: "appt-morning",
  start: new Date(2026, 7, 14, 9, 0, 0, 0),
  end: new Date(2026, 7, 14, 10, 0, 0, 0),
});
const overnight = appointment({
  id: "appt-overnight",
  start: new Date(2026, 7, 14, 23, 0, 0, 0),
  end: new Date(2026, 7, 15, 1, 0, 0, 0),
});
const spanning = appointment({
  id: "appt-span",
  start: new Date(2026, 7, 14, 22, 0, 0, 0),
  end: new Date(2026, 7, 16, 8, 0, 0, 0),
});

const weekMap = buildWeekDayMap(
  [overnight, morning, spanning],
  types,
  "2026-08-09" as DayKey,
);

assert.deepEqual(
  weekMap["2026-08-14" as DayKey]?.map((event) => event.id),
  ["appt-morning", "appt-span", "appt-overnight"],
);
assert.deepEqual(
  weekMap["2026-08-15" as DayKey]?.map((event) => event.id),
  ["appt-span", "appt-overnight"],
);
assert.equal(
  weekMap["2026-08-16" as DayKey],
  undefined,
  "week map only fills the seven days of the requested week start",
);
assert.equal(weekMap["2026-08-13" as DayKey], undefined);

console.log("buildWeekDayMap.test.ts: all tests passed");
