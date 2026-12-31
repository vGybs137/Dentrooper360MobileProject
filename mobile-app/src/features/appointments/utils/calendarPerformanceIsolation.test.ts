import assert from "node:assert/strict";

import { buildLocalOnlyCalendarPerformanceRaw } from "./buildLocalOnlyCalendarPerformanceRaw";
import { clinicHasForeignCalendarPerformanceAppointments } from "./clinicHasForeignCalendarPerformanceAppointments";
import { isCalendarPerformanceBaselineEnabled } from "./isCalendarPerformanceBaselineEnabled";
import { isCalendarPerformanceRecordExcludedFromPush } from "./isCalendarPerformanceRecordExcludedFromPush";
import { parseCalendarPerformanceFixtureRegistry } from "./parseCalendarPerformanceFixtureRegistry";
import { sanitizeCalendarPerformanceClinicFileId } from "./sanitizeCalendarPerformanceClinicFileId";
import { selectCalendarPerformanceFixtureIdsToDestroy } from "./selectCalendarPerformanceFixtureIdsToDestroy";
import { serializeCalendarPerformanceFixtureRegistry } from "./serializeCalendarPerformanceFixtureRegistry";

assert.equal(isCalendarPerformanceRecordExcludedFromPush("synced"), true);
assert.equal(isCalendarPerformanceRecordExcludedFromPush("created"), false);
assert.equal(isCalendarPerformanceRecordExcludedFromPush("updated"), false);
assert.equal(isCalendarPerformanceRecordExcludedFromPush("deleted"), false);

assert.equal(
  clinicHasForeignCalendarPerformanceAppointments([], []),
  false,
);
assert.equal(
  clinicHasForeignCalendarPerformanceAppointments(["fix-1"], ["fix-1"]),
  false,
);
assert.equal(
  clinicHasForeignCalendarPerformanceAppointments(
    ["fix-1", "real-1"],
    ["fix-1"],
  ),
  true,
);

assert.deepEqual(
  selectCalendarPerformanceFixtureIdsToDestroy(
    ["fix-1", "fix-2"],
    ["fix-1", "real-subject-CAL-T-003", "fix-2"],
  ),
  ["fix-1", "fix-2"],
);
assert.deepEqual(
  selectCalendarPerformanceFixtureIdsToDestroy(
    ["fix-1"],
    ["real-1", "CAL-T-003-looking"],
  ),
  [],
);

const raw = buildLocalOnlyCalendarPerformanceRaw({
  id: "fixture-id-1",
  providerId: "provider-1",
  locationId: "location-1",
  fixture: {
    fixtureKey: "typical:2026-08-14:0",
    subject: "CAL-T-003 typical 2026-08-14 01",
    startTime: new Date("2026-08-14T10:00:00"),
    endTime: new Date("2026-08-14T10:45:00"),
  },
});
assert.equal(raw._status, "synced");
assert.equal(isCalendarPerformanceRecordExcludedFromPush(raw._status), true);
assert.equal(raw.id, "fixture-id-1");

const registry = parseCalendarPerformanceFixtureRegistry(
  serializeCalendarPerformanceFixtureRegistry({
    clinicId: "clinic-a",
    dataset: "dense",
    ids: ["a", "b"],
  }),
  "clinic-a",
);
assert.deepEqual(registry.ids, ["a", "b"]);
assert.throws(() =>
  parseCalendarPerformanceFixtureRegistry(
    serializeCalendarPerformanceFixtureRegistry({
      clinicId: "clinic-a",
      dataset: "dense",
      ids: ["a"],
    }),
    "clinic-b",
  ),
);

assert.equal(sanitizeCalendarPerformanceClinicFileId("clinic/a"), "clinic_a");
assert.equal(isCalendarPerformanceBaselineEnabled(undefined, false), false);
assert.equal(isCalendarPerformanceBaselineEnabled("1", false), true);
assert.equal(isCalendarPerformanceBaselineEnabled("0", true), false);
assert.equal(isCalendarPerformanceBaselineEnabled(undefined, true), true);

console.log("calendarPerformanceIsolation.test.ts: all tests passed");
