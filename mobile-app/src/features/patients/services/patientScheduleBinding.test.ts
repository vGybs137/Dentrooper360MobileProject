import assert from "node:assert/strict";

import {
  patientScheduleBinding,
  type PatientSchedulePort,
} from "./patientScheduleBinding";

assert.throws(
  () => patientScheduleBinding.require(),
  /not bound/,
  "require() must fail loudly before bootstrap binds the port",
);

const opened: unknown[] = [];
const port: PatientSchedulePort = {
  openAddAppointment: (patient) => {
    opened.push(patient);
  },
  toDayKey: (date) => date.toISOString().slice(0, 10),
  DayGroup: () => null,
  AppointmentListItem: () => null,
};

patientScheduleBinding.bind(port);
const bound = patientScheduleBinding.require();
assert.equal(bound, port);

const patient = { id: "patient-1", displayName: "Test Patient" };
bound.openAddAppointment(patient as Parameters<PatientSchedulePort["openAddAppointment"]>[0]);
assert.deepEqual(opened, [patient]);

console.log("patientScheduleBinding: all assertions passed");
