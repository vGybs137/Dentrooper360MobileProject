import assert from "node:assert/strict";

import schema from "./schema";

function columnNames(tableName: string): string[] {
  const table = schema.tables[tableName];
  assert.ok(table, `missing table ${tableName}`);
  return table.columnArray.map((column) => column.name).sort();
}

function column(tableName: string, columnName: string) {
  const table = schema.tables[tableName];
  assert.ok(table, `missing table ${tableName}`);
  const found = table.columnArray.find((entry) => entry.name === columnName);
  assert.ok(found, `missing column ${tableName}.${columnName}`);
  return found;
}

assert.equal(schema.version, 7);

assert.deepEqual(columnNames("appointments"), [
  "description",
  "end_time",
  "location_id",
  "patient_id",
  "provider_id",
  "start_time",
  "status",
  "subject",
  "type_id",
]);
assert.equal(column("appointments", "patient_id").isOptional, true);
assert.equal(column("appointments", "location_id").isOptional, true);
assert.equal(column("appointments", "start_time").type, "number");
assert.equal(column("appointments", "end_time").type, "number");

assert.deepEqual(columnNames("locations"), ["name_ar", "name_en", "name_fr"]);
assert.equal(
  schema.tables.locations?.columnArray.some(
    (entry) => entry.name === "parent_location",
  ),
  false,
  "current location schema has no hierarchy fields (CAL-F-033)",
);

assert.deepEqual(columnNames("provider_working_hours"), [
  "day_of_week",
  "end_hour",
  "provider_id",
  "start_hour",
]);

console.log("appointmentSchemaContract.test.ts: all tests passed");
