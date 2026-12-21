import { colorFromPatientInitials } from "./colorFromPatientInitials";
import { initialsFromPatientName } from "./initialsFromPatientName";
import type { PatientInitialsColors } from "./patientInitials.types";

export function patientInitialsColorsFromName(
  name: string,
  options?: { isDark?: boolean },
): PatientInitialsColors {
  return colorFromPatientInitials(initialsFromPatientName(name), options);
}
