const CLINIC_APP_SEGMENTS = new Set([
  "(tabs)",
  "appointments",
  "patients",
  "payments",
  "recalls",
]);

export function isClinicAppSegment(
  segment: string | undefined,
): segment is string {
  return Boolean(segment && CLINIC_APP_SEGMENTS.has(segment));
}
