import { t } from "@/localization";

export function formatPatientNextVisit(
  nextVisit: string | null | undefined,
): string {
  return nextVisit?.trim() || t("patients:card.nextVisitNone");
}
