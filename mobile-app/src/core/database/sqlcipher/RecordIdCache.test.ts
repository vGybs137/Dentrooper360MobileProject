import assert from "node:assert/strict";

import { RecordIdCache } from "./RecordIdCache";
import { rememberBatchCache } from "./rememberBatchCache";

const hours = { id: "provider@3-Mon", day_of_week: 1 };
const appointment = { id: "appt-1", subject: "Checkup" };

const cache = new RecordIdCache();
const first = cache.compact("provider_working_hours", [hours]);
assert.deepEqual(first, [hours]);

const second = cache.compact("provider_working_hours", [hours]);
assert.deepEqual(second, ["provider@3-Mon"]);

const otherTable = cache.compact("appointments", [appointment]);
assert.deepEqual(otherTable, [appointment]);
assert.deepEqual(cache.compact("appointments", [appointment]), ["appt-1"]);

const numericId = { id: 3, name: "ignored" };
assert.deepEqual(cache.compact("appointment_types", [numericId]), [numericId]);

rememberBatchCache(cache, [
  [1, "appointment_types", "insert", [["type-1", "synced"]]],
  [0, null, "update", [["synced", "type-1"]]],
  [-1, "appointments", "delete", [["appt-1"]]],
]);

assert.equal(cache.isCached("appointment_types", "type-1"), true);
assert.equal(cache.isCached("appointments", "appt-1"), false);
assert.deepEqual(cache.compact("appointment_types", [{ id: "type-1" }]), ["type-1"]);

cache.clear();
assert.equal(cache.isCached("appointment_types", "type-1"), false);
assert.deepEqual(cache.compact("provider_working_hours", [hours]), [hours]);
