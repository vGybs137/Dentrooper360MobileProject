import type { PatientCardData } from "./patientCardData.types";
import { formatPatientPhone } from "./formatPatientPhone";

function phoneDigits(value: string): string {
  return value.replace(/\D/g, "");
}

type PatientSearchFields = Pick<
  PatientCardData,
  "displayName" | "countryCode" | "phoneNumber"
>;

/** Match patient display name or phone (formatted or digits-only). */
export function patientMatchesSearch(
  patient: PatientSearchFields,
  search: string,
): boolean {
  const query = search.trim();
  if (!query) {
    return true;
  }

  const lowerQuery = query.toLowerCase();
  if (patient.displayName.toLowerCase().includes(lowerQuery)) {
    return true;
  }

  const formattedPhone = formatPatientPhone(
    patient.countryCode,
    patient.phoneNumber,
  );
  if (formattedPhone?.toLowerCase().includes(lowerQuery)) {
    return true;
  }

  const queryDigits = phoneDigits(query);
  if (queryDigits.length === 0) {
    return false;
  }

  const patientDigits = phoneDigits(
    [patient.countryCode, patient.phoneNumber].filter(Boolean).join(""),
  );
  return patientDigits.includes(queryDigits);
}
