import type { Patient } from "@/core/database";

export function formatPatientName(
  patient: Pick<Patient, "firstName" | "fatherName" | "lastName">,
): string {
  return [patient.firstName, patient.fatherName, patient.lastName]
    .map((part) => part?.trim())
    .filter(Boolean)
    .join(" ");
}
