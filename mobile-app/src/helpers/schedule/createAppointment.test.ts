import assert from "node:assert/strict";

import {
  applyNewAppointmentCreateFields,
  DEFAULT_APPOINTMENT_STATUS,
  type NewAppointmentRecordFields,
} from "./appointmentCreateFields";

const startTime = new Date("2026-12-19T09:00:00.000Z");
const endTime = new Date("2026-12-19T09:30:00.000Z");

function emptyRecord(): NewAppointmentRecordFields {
  return {
    providerId: "",
    patientId: "old-patient",
    typeId: "old-type",
    locationId: "old-location",
    subject: "old",
    status: "Confirmed",
    description: "old",
    startTime: new Date("2026-01-01T00:00:00.000Z"),
    endTime: new Date("2026-01-01T00:30:00.000Z"),
  };
}

const record = emptyRecord();
applyNewAppointmentCreateFields(record, {
  providerId: "provider-1",
  patientId: "patient-1",
  typeId: "type-1",
  locationId: "location-1",
  subject: "Checkup",
  description: "  Bring x-rays  ",
  startTime,
  endTime,
});

assert.equal(record.providerId, "provider-1");
assert.equal(record.patientId, "patient-1");
assert.equal(record.typeId, "type-1");
assert.equal(record.locationId, "location-1");
assert.equal(record.subject, "Checkup");
assert.equal(record.status, DEFAULT_APPOINTMENT_STATUS);
assert.equal(record.status, "New");
assert.equal(record.description, "Bring x-rays");
assert.equal(record.startTime, startTime);
assert.equal(record.endTime, endTime);

const blankDescription = emptyRecord();
applyNewAppointmentCreateFields(blankDescription, {
  providerId: "provider-1",
  patientId: null,
  typeId: null,
  locationId: "location-1",
  subject: "Walk-in",
  description: "   ",
  startTime,
  endTime,
});
assert.equal(blankDescription.patientId, null);
assert.equal(blankDescription.typeId, null);
assert.equal(blankDescription.description, null);

const omittedDescription = emptyRecord();
applyNewAppointmentCreateFields(omittedDescription, {
  providerId: "provider-1",
  patientId: "patient-1",
  typeId: "type-1",
  locationId: "location-1",
  subject: "Follow-up",
  startTime,
  endTime,
});
assert.equal(omittedDescription.description, null);

console.log("createAppointment: all assertions passed");
