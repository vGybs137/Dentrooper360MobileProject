import type { ClinicMembership } from "@/features/clinics";

import type { ClinicLabelTranslate } from "./listedClinic.types";

export function clinicFallbackLabel(
  clinic: Pick<ClinicMembership, "customerId" | "clinicDisplayName">,
  t: ClinicLabelTranslate,
): string {
  const name = clinic.clinicDisplayName?.trim();
  if (name) {
    return name;
  }
  const id = clinic.customerId;
  return t("settings:clinics.fallbackName", {
    idPrefix: id.length > 8 ? id.slice(0, 8) : id,
  });
}
