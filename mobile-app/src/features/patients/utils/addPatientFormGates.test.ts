import assert from "node:assert/strict";

import { addPatientFormGates } from "./addPatientFormGates";

const start = new Date(2026, 7, 14, 2, 0, 0, 0);
const end = new Date(2026, 7, 14, 3, 0, 0, 0);

const readyWithoutPatientFields = addPatientFormGates({
  fields: {
    addAppointment: true,
    locationId: "loc-1",
    subject: "Walk-in",
    startTime: start,
    endTime: end,
  },
  isEditing: false,
  isSubmitting: false,
  hasDuplicate: false,
});
assert.equal(readyWithoutPatientFields.canGoNext, false);
assert.equal(
  readyWithoutPatientFields.canSubmit,
  true,
  "appointment submit currently does not re-check patient essentials",
);

const missingLocation = addPatientFormGates({
  fields: {
    addAppointment: true,
    subject: "Walk-in",
    startTime: start,
    endTime: end,
  },
  isEditing: false,
  isSubmitting: false,
  hasDuplicate: false,
});
assert.equal(missingLocation.canSubmit, false);

const invalidInterval = addPatientFormGates({
  fields: {
    addAppointment: true,
    locationId: "loc-1",
    subject: "Walk-in",
    startTime: end,
    endTime: start,
  },
  isEditing: false,
  isSubmitting: false,
  hasDuplicate: false,
});
assert.equal(invalidInterval.canSubmit, false);

const overnightOutOfHours = addPatientFormGates({
  fields: {
    firstName: "Synthetic",
    lastName: "Patient",
    countryCode: "961",
    phoneNumber: "70111222",
    addAppointment: true,
    locationId: "loc-1",
    subject: "Night",
    startTime: start,
    endTime: end,
  },
  isEditing: false,
  isSubmitting: false,
  hasDuplicate: false,
});
assert.equal(overnightOutOfHours.canGoNext, true);
assert.equal(
  overnightOutOfHours.canSubmit,
  true,
  "add-patient currently allows 02:00-03:00 without a working-hours check (CAL-F-025)",
);

const noAppointment = addPatientFormGates({
  fields: {
    firstName: "Synthetic",
    lastName: "Patient",
    countryCode: "961",
    phoneNumber: "70111222",
    addAppointment: false,
  },
  isEditing: false,
  isSubmitting: false,
  hasDuplicate: false,
});
assert.equal(noAppointment.canSubmit, true);

console.log("addPatientFormGates.test.ts: all tests passed");
