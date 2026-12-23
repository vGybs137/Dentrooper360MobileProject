import assert from "node:assert/strict";

import {
  addPatientAppointmentBinding,
  type AddPatientAppointmentPort,
} from "./addPatientAppointmentBinding";

assert.throws(
  () => addPatientAppointmentBinding.require(),
  /not bound/,
  "require() must fail loudly before bootstrap binds the port",
);

const port: AddPatientAppointmentPort = {
  useAppointmentFormOptions: () => ({ locations: [], types: [] }),
  defaultAppointmentStart: () => new Date(0),
  getDefaultAppointmentDurationMinutes: () => 30,
  getDefaultLocationId: () => null,
  resolveDefaultLocationId: () => null,
  combineDateAndTime: (date) => date,
  buildAppointmentSubject: (patient) => patient.displayName,
  createAppointment: async () => undefined,
  AppointmentDetailsStep: () => null,
};

addPatientAppointmentBinding.bind(port);
assert.equal(addPatientAppointmentBinding.require(), port);

console.log("addPatientAppointmentBinding: all assertions passed");
