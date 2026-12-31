/** Filesystem-safe clinic key for the local fixture identity registry. */
export function sanitizeCalendarPerformanceClinicFileId(clinicId: string): string {
  const trimmed = clinicId.trim();
  if (!trimmed) {
    throw new Error("Calendar performance fixture registry requires a clinic id.");
  }

  return trimmed.replace(/[^A-Za-z0-9._-]/g, "_");
}
