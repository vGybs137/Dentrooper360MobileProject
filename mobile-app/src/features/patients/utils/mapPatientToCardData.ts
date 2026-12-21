import type { Patient } from "@/core/database";
import { t } from "@/localization";

import { formatPatientName } from "./formatPatientName";
import type { PatientCardData } from "./patientCardData.types";

export function mapPatientToCardData(
  patient: Patient,
  nextVisit: string | null = null,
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
    nextVisit,
  };
}
