import type { AddPatientFields } from "../utils/addPatientForm.types";

export const ADD_PATIENT_ESSENTIALS_FIELDS = [
  "firstName",
  "lastName",
  "countryCode",
  "phoneNumber",
] as const satisfies readonly (keyof AddPatientFields)[];
