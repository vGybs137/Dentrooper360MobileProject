/** True when the clinic database contains any appointment that is not a tracked fixture. */
export function clinicHasForeignCalendarPerformanceAppointments(
  appointmentIds: readonly string[],
  trackedFixtureIds: readonly string[],
): boolean {
  if (appointmentIds.length === 0) {
    return false;
  }

  const tracked = new Set(trackedFixtureIds);
  return appointmentIds.some((id) => !tracked.has(id));
}
