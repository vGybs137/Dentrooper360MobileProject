import {
  formatPatientName,
  type PatientCardData,
  type PatientDetailsData,
} from "@/features/patients";
import { t } from "@/localization";

export function toAppointmentPatientDraft(
  patient: PatientDetailsData,
): PatientCardData {
  return {
    id: patient.id,
    displayName: formatPatientName(patient) || t("common:patient.unnamed"),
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
