import dayjs from "dayjs";

import type Appointment from "@/database/models/Appointment";
import {
  applyNewAppointmentCreateFields,
  DEFAULT_APPOINTMENT_STATUS,
  type NewAppointmentFields,
} from "./appointmentCreateFields";
import { generateGuid } from "@/helpers/ui/guid";

export { DEFAULT_APPOINTMENT_STATUS, type NewAppointmentFields };

/** Next whole hour from now — shared default for new appointment slots. */
export function defaultAppointmentStart(): Date {
  return dayjs().add(1, "hour").startOf("hour").toDate();
}

/** Apply create fields for a new appointment (status `New`, new guid). */
export function applyNewAppointmentFields(
  record: Appointment,
  fields: NewAppointmentFields,
): void {
  record._raw.id = generateGuid();
  applyNewAppointmentCreateFields(record, fields);
}
