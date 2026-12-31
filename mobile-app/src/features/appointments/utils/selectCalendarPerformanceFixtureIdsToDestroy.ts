/**
 * Clear only explicitly tracked fixture identities.
 * Subject text is ignored so a real appointment cannot be deleted by prefix.
 */
export function selectCalendarPerformanceFixtureIdsToDestroy(
  trackedFixtureIds: readonly string[],
  existingAppointmentIds: readonly string[],
): string[] {
  const existing = new Set(existingAppointmentIds);
  return trackedFixtureIds.filter((id) => existing.has(id));
}
