import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

import { selectionOutsideWorkingHours } from "./selectionOutsideWorkingHours";
import { selectionOverlapsBusyIntervals } from "./selectionOverlapsBusyIntervals";

const featureRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const patientsRoot = path.resolve(featureRoot, "../patients");

function readFile(absolutePath: string): string {
  return fs.readFileSync(absolutePath, "utf8");
}

const formSource = readFile(path.join(featureRoot, "hooks/useAddAppointmentForm.ts"));
const quickAddSource = readFile(
  path.join(featureRoot, "quick-add/createMonthQuickAddAppointment.ts"),
);
const createSource = readFile(
  path.join(featureRoot, "services/createAppointment.ts"),
);
const addPatientGates = readFile(
  path.join(patientsRoot, "utils/addPatientFormGates.ts"),
);

assert.match(formSource, /dayjs\(data\.endTime\)\.isAfter\(dayjs\(data\.startTime\)\)/);
assert.match(formSource, /if \(outsideWorkingHours\)/);
assert.match(formSource, /patientId: data\.patientId \|\| null/);
assert.match(formSource, /schedule:form\.error\.outsideHours/);

assert.match(quickAddSource, /selectionOutsideWorkingHours\(/);
assert.match(quickAddSource, /schedule:quickAdd\.error\.outsideHours/);
assert.match(quickAddSource, /if \(!targetHours\)/);

assert.match(addPatientGates, /Boolean\(fields\.locationId\)/);
assert.match(addPatientGates, /dayjs\(fields\.endTime\)\.isAfter\(dayjs\(fields\.startTime\)\)/);
assert.doesNotMatch(
  addPatientGates,
  /outsideWorkingHours|selectionOutsideWorkingHours|hoursForDayKey/,
  "add-patient gates currently skip working-hours blocking (CAL-F-025)",
);

assert.match(createSource, /patientId: string \| null/);
assert.match(createSource, /DEFAULT_APPOINTMENT_STATUS = "New"/);
assert.doesNotMatch(
  createSource,
  /endTime\.getTime\(\) <= startTime|end > start|isAfter/,
  "record creation currently copies start/end without an interval check",
);

const dayStartMs = new Date(2026, 7, 14, 0, 0, 0, 0).getTime();
const outsideStart = new Date(2026, 7, 14, 5, 0, 0, 0).getTime();
const outsideEnd = new Date(2026, 7, 14, 6, 0, 0, 0).getTime();
const hours = { startHour: 6, endHour: 22 };

assert.equal(
  selectionOutsideWorkingHours(outsideStart, outsideEnd, dayStartMs, hours),
  true,
  "schedule form and quick-add currently treat this selection as outside hours",
);
assert.equal(
  selectionOverlapsBusyIntervals(outsideStart, outsideEnd, [
    { startTime: outsideStart, endTime: outsideEnd },
  ]),
  true,
);

console.log("appointmentCreateValidation.test.ts: all tests passed");
