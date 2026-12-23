import type { Patient } from "@/core/database";

import { getDefaultPatientCountryCode } from "../state/patientPreferencesStore";
import type { AddPatientFields } from "./addPatientForm.types";
import { buildAddPatientDefaultValues } from "./buildAddPatientDefaultValues";
import { formatAgeInput } from "./formatAgeInput";
import { formatPatientName } from "./formatPatientName";

/** Edit-mode form values: the stored patient over fresh appointment defaults. */
export function addPatientFieldsFromRecord(record: Patient): AddPatientFields {
  return {
    ...buildAddPatientDefaultValues(),
    firstName: record.firstName?.trim() ?? "",
    fatherName: record.fatherName?.trim() ?? "",
    lastName: record.lastName?.trim() ?? "",
    age: formatAgeInput(record.birthDate),
    gender: record.gender?.trim() ?? "",
    countryCode: record.countryCode?.trim() || getDefaultPatientCountryCode(),
    phoneNumber: record.phoneNumber?.trim() ?? "",
    emailAddress: record.emailAddress?.trim() ?? "",
    address: record.address?.trim() ?? "",
    referralSource: record.referralSource?.trim() ?? "",
    isVip: record.isVip,
    subject: formatPatientName(record) || "",
  };
}
