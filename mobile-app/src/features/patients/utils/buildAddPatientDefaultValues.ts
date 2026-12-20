import dayjs from "dayjs";

import { addPatientAppointmentBinding } from "../services/addPatientAppointmentBinding";
import { getDefaultPatientCountryCode } from "../state/patientPreferencesStore";
import type { AddPatientFields } from "./addPatientForm.types";

export function buildAddPatientDefaultValues(): AddPatientFields {
  const appointment = addPatientAppointmentBinding.require();
  const start = appointment.defaultAppointmentStart();
  return {
    firstName: "",
    fatherName: "",
    lastName: "",
    age: "",
    gender: "",
    countryCode: getDefaultPatientCountryCode(),
    phoneNumber: "",
    emailAddress: "",
    address: "",
    referralSource: "",
    isVip: false,
    addAppointment: false,
    subject: "",
    typeId: "",
    locationId: appointment.getDefaultLocationId() ?? "",
    startTime: start,
    endTime: dayjs(start)
      .add(appointment.getDefaultAppointmentDurationMinutes(), "minute")
      .toDate(),
    description: "",
  };
}
