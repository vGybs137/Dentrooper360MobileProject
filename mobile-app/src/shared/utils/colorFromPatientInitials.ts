import type { PatientInitialsColors } from "./patientInitials.types";

/** Spread hues for visually distinct avatars; anchored near brand teal (175deg). */
const AVATAR_HUES = [175, 205, 235, 265, 295, 325, 355, 25, 55, 95, 135];

function hashString(value: string): number {
  let hash = 0;

  for (let index = 0; index < value.length; index++) {
    hash = value.charCodeAt(index) + ((hash << 5) - hash);
  }

  return Math.abs(hash);
}

/** Deterministic avatar colors from patient initials. */
export function colorFromPatientInitials(
  initials: string,
  options?: { isDark?: boolean },
): PatientInitialsColors {
  const key = initials.trim().toUpperCase() || "?";
  const hue = AVATAR_HUES[hashString(key) % AVATAR_HUES.length]!;

  if (options?.isDark) {
    return {
      background: `hsla(${hue}, 42%, 32%, 0.72)`,
      foreground: `hsl(${hue}, 72%, 78%)`,
    };
  }

  return {
    background: `hsl(${hue}, 58%, 91%)`,
    foreground: `hsl(${hue}, 48%, 30%)`,
  };
}
