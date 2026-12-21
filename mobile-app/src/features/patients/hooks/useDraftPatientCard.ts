import { useMemo } from "react";

import { t } from "@/localization";

import type { PatientCardData } from "../utils/patientCardData.types";

type DraftPatientCardInput = {
  editingPatientId: string | null;
  firstName?: string;
  fatherName?: string;
  lastName?: string;
  countryCode?: string;
  phoneNumber?: string;
  isVip?: boolean;
};

/** Patient card for the patient being entered, shown on the appointment step. */
export function useDraftPatientCard({
  editingPatientId,
  firstName,
  fatherName,
  lastName,
  countryCode,
  phoneNumber,
  isVip,
}: DraftPatientCardInput): PatientCardData {
  const draftDisplayName = useMemo(() => {
    return (
      [firstName, fatherName, lastName]
        .map((part) => part?.trim())
        .filter(Boolean)
        .join(" ") || t("common:patient.newPatient")
    );
  }, [fatherName, firstName, lastName]);

  return useMemo(
    () => ({
      id: editingPatientId ?? "draft",
      displayName: draftDisplayName,
      countryCode: countryCode?.trim() || null,
      phoneNumber: phoneNumber?.trim() || null,
      isVip: isVip ?? false,
      balance: null,
      currency: null,
      profilePhoto: null,
      fileDate: null,
      nextVisit: null,
    }),
    [countryCode, draftDisplayName, editingPatientId, isVip, phoneNumber],
  );
}
