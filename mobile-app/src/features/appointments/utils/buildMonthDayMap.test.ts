import assert from "node:assert/strict";

import type { Appointment } from "@/core/database";

import { buildMonthDayMap } from "./buildMonthDayMap";
import type { AppointmentTypeLookup } from "./scheduleAppointmentPreview.types";
import type { DayKey } from "./calendar";

function appointment(partial: {
  id: string;
  start: Date;
  end: Date;
  subject?: string;
  typeId?: string | null;
}): Appointment {
  return {
    id: partial.id,
    startTime: partial.start,
    endTime: partial.end,
    subject: partial.subject ?? partial.id,
    type: { id: partial.typeId ?? null },
  } as unknown as Appointment;
}

const types: AppointmentTypeLookup = new Map([
  ["type-clean", { color: "#336699", name: "Cleaning" }],
]);

const morning = appointment({
  id: "appt-morning",
  start: new Date(2026, 7, 14, 9, 0, 0, 0),
  end: new Date(2026, 7, 14, 10, 0, 0, 0),
  typeId: "type-clean",
});
const overnight = appointment({
  id: "appt-overnight",
  start: new Date(2026, 7, 14, 23, 0, 0, 0),
  end: new Date(2026, 7, 15, 1, 0, 0, 0),
});
const laterSameStart = appointment({
  id: "appt-b",
  start: new Date(2026, 7, 14, 9, 0, 0, 0),
  end: new Date(2026, 7, 14, 9, 30, 0, 0),
});
const earlierSameStart = appointment({
  id: "appt-a",
  start: new Date(2026, 7, 14, 9, 0, 0, 0),
  end: new Date(2026, 7, 14, 9, 45, 0, 0),
});

const monthMap = buildMonthDayMap(
  [laterSameStart, overnight, morning, earlierSameStart],
  types,
);
assert.deepEqual(
  monthMap["2026-08-14" as DayKey]?.map((event) => event.id),
  ["appt-b", "appt-morning", "appt-a", "appt-overnight"],
  "month map sorts by start time and keeps input order for identical starts",
);
assert.equal(
  monthMap["2026-08-15" as DayKey],
  undefined,
  "month map currently buckets by start day only, so overnight continuation is absent",
);
assert.equal(monthMap["2026-08-14" as DayKey]?.[1]?.color, "#336699");
assert.equal(monthMap["2026-08-14" as DayKey]?.[1]?.typeName, "Cleaning");

console.log("buildMonthDayMap.test.ts: all tests passed");
