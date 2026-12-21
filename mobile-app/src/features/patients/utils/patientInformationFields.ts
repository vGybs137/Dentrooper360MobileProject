import { displayOrEmpty } from "@/localization";

import type { PatientOverviewField } from "../components/patient-details/PatientOverviewTab";
import type { PatientDetailsData } from "../hooks/usePatientDetails";
import { formatPatientBalance } from "./formatPatientBalance";
import { formatPatientPhone } from "./formatPatientPhone";

export function patientInformationFields(
  patient: PatientDetailsData,
  currencySymbol: string | null | undefined,
  t: (key: string) => string,
): PatientOverviewField[] {
  const phone = displayOrEmpty(
    formatPatientPhone(patient.countryCode, patient.phoneNumber),
    t("common:empty.noPhone"),
  );
  const email = displayOrEmpty(
    patient.emailAddress,
    t("common:empty.noEmail"),
  );
  const address = displayOrEmpty(
    patient.address,
    t("common:empty.noAddress"),
  );
  const referral = displayOrEmpty(
    patient.referralSource,
    t("patients:details.noReferral"),
  );
  const hasBalance = patient.balance != null && patient.balance !== 0;

  return [
    { label: t("patients:details.phone"), ...phone },
    { label: t("patients:details.email"), ...email },
    { label: t("patients:details.address"), ...address },
    {
      label: t("patients:details.balance"),
      value: hasBalance
        ? formatPatientBalance(
            patient.balance,
            patient.currency ?? currencySymbol ?? null,
          )
        : t("patients:details.noBalance"),
      empty: !hasBalance,
    },
    { label: t("patients:details.referralSource"), ...referral },
    {
      label: t("common:vip.status"),
      value: patient.isVip ? t("common:vip.vip") : t("common:vip.normal"),
    },
  ];
}
