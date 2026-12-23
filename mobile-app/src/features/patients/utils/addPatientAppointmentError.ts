import dayjs from "dayjs";

import { t } from "@/localization";

import type { AddPatientFields } from "./addPatientForm.types";

/** Submit-time appointment validation message, or null when the appointment step is valid. */
export function addPatientAppointmentError(
  data: Pick<AddPatientFields, "addAppointment" | "startTime" | "endTime" | "locationId">,
): string | null {
  if (!data.addAppointment) {
    return null;
  }
  if (!dayjs(data.endTime).isAfter(dayjs(data.startTime))) {
    return t("errors:form.endAfterStart");
  }
  if (!data.locationId) {
    return t("patients:form.error.selectLocation");
  }
  return null;
}
