import { clinicFallbackLabel } from "./clinicFallbackLabel";
import type { ClinicLabelTranslate, ListedClinic } from "./listedClinic.types";

export function listedClinicLabel(clinic: ListedClinic, t: ClinicLabelTranslate): string {
  return clinic.profileName?.trim() || clinicFallbackLabel(clinic, t);
}
