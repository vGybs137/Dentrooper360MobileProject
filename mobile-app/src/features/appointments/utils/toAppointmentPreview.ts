import type { Appointment } from "@/core/database";
import { t } from "@/localization";

import type { MonthDayEventPreview } from "../types";
import type { AppointmentTypeLookup } from "./scheduleAppointmentPreview.types";

export function toAppointmentPreview(
  appointment: Appointment,
  types: AppointmentTypeLookup,
): MonthDayEventPreview {
  const typeId = appointment.type.id;
  const type = typeId ? types.get(typeId) : undefined;
  return {
    id: appointment.id,
    title:
      appointment.subject?.trim() || t("schedule:add.defaultSubject"),
    color: type?.color ?? null,
    typeName: type?.name ? type.name : null,
    startTime: appointment.startTime.getTime(),
    endTime: appointment.endTime.getTime(),
  };
}
