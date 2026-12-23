import type { PatientCardData } from "./patientCardData.types";

export function patientStillSelectedInText(
  text: string,
  patient: Pick<PatientCardData, "displayName">,
): boolean {
  return text.toLowerCase().includes(patient.displayName.toLowerCase());
}
