import type { PatientDetailsData } from "../hooks/usePatientDetails";
import type { PatientCardData } from "./patientCardData.types";

/** Patient card handed to the add-appointment sheet from the patient details screen. */
export function patientAppointmentDraft(
  patient: PatientDetailsData,
  displayName: string,
): PatientCardData {
  return {
    id: patient.id,
    displayName,
    countryCode: patient.countryCode?.trim() || null,
    phoneNumber: patient.phoneNumber?.trim() || null,
    isVip: patient.isVip,
    balance: patient.balance,
    currency: patient.currency,
    profilePhoto: patient.profilePhoto,
    fileDate: patient.fileDate,
    nextVisit: null,
  };
}
