import { formatPatientPhone } from "@/features/patients";

export type AppointmentSubjectPatient = {
  displayName: string;
  countryCode?: string | null;
  phoneNumber?: string | null;
};

/**
 * Persisted subject: patient display name + phone (same as quick-add).
 * Phone omitted when missing/blank.
 */
export function buildAppointmentSubjectFromPatient(
  patient: AppointmentSubjectPatient,
): string {
  const phone = formatPatientPhone(patient.countryCode, patient.phoneNumber);
  return [patient.displayName.trim(), phone].filter(Boolean).join(" ");
}
