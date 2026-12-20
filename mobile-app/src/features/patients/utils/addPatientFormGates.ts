import dayjs from "dayjs";

import type { AddPatientFields } from "./addPatientForm.types";
import { hasRequiredPatientEssentials } from "./hasRequiredPatientEssentials";

type AddPatientFormGatesInput = {
  fields: Partial<AddPatientFields>;
  isEditing: boolean;
  isSubmitting: boolean;
  hasDuplicate: boolean;
};

/** Whether the sheet may leave the essentials step and whether it may submit. */
export function addPatientFormGates({
  fields,
  isEditing,
  isSubmitting,
  hasDuplicate,
}: AddPatientFormGatesInput) {
  const canGoNext =
    hasRequiredPatientEssentials({
      firstName: fields.firstName ?? "",
      lastName: fields.lastName ?? "",
      countryCode: fields.countryCode ?? "",
      phoneNumber: fields.phoneNumber ?? "",
    }) &&
    (isEditing || !hasDuplicate);

  const canSubmit =
    !isSubmitting &&
    (!fields.addAppointment ||
      (Boolean(fields.locationId) &&
        Boolean((fields.subject ?? "").trim()) &&
        dayjs(fields.endTime).isAfter(dayjs(fields.startTime))));

  return { canGoNext, canSubmit };
}
