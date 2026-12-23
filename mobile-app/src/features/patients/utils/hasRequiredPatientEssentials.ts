import type { AddPatientFields } from "./addPatientForm.types";

export function hasRequiredPatientEssentials(data: Pick<
  AddPatientFields,
  "firstName" | "lastName" | "countryCode" | "phoneNumber"
>) {
  return (
    data.firstName.trim().length > 0 &&
    data.lastName.trim().length > 0 &&
    data.countryCode.trim().length > 0 &&
    data.phoneNumber.trim().length > 0
  );
}
