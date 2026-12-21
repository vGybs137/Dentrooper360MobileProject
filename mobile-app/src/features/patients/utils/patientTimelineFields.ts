import { formatDisplayDate } from "@/localization";

import type { PatientOverviewField } from "../components/patient-details/PatientOverviewTab";
import type { PatientDetailsData } from "../hooks/usePatientDetails";
import { formatNextVisitLabel } from "./formatNextVisitLabel";

export function patientTimelineFields(
  patient: PatientDetailsData,
  nextAppointment: Date | null,
  t: (key: string) => string,
): PatientOverviewField[] {
  const birthDate = formatDisplayDate(patient.birthDate);
  const fileDate = formatDisplayDate(patient.fileDate);
  const nextVisitLabel = nextAppointment
    ? formatNextVisitLabel(nextAppointment)
    : null;

  return [
    { label: t("patients:details.birthDate"), ...birthDate },
    { label: t("patients:details.fileDate"), ...fileDate },
    {
      label: t("patients:details.nextAppointment"),
      value: nextVisitLabel ?? t("common:empty.noneScheduled"),
      empty: !nextVisitLabel,
    },
  ];
}
