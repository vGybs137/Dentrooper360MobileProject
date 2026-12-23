import { mapPatientToCardData } from "@/features/patients";

import type { AppointmentDetails } from "../hooks/useAppointmentDetails";

/** Add-appointment sheet values for editing an existing appointment. */
export function appointmentEditDraft({ appointment, patient, type, location }: AppointmentDetails) {
  return {
    appointmentId: appointment.id,
    patientId: appointment.patientId,
    patient: patient ? mapPatientToCardData(patient) : null,
    subject: appointment.subject?.trim() || "",
    typeId: type?.id ?? appointment.typeId ?? "",
    locationId: location?.id ?? appointment.locationId ?? "",
    start: appointment.startTime,
    end: appointment.endTime,
    description: appointment.description?.trim() || "",
  };
}
