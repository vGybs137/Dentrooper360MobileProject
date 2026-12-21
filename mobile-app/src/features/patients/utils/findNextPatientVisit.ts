import type { PatientAppointmentItem } from "../hooks/usePatientAppointments";

/** Next upcoming appointment start time for hero KPIs. */
export function findNextPatientVisit(
  appointments: readonly PatientAppointmentItem[],
): Date | null {
  const now = Date.now();
  const upcoming = appointments
    .filter((item) => item.startTime.getTime() >= now)
    .sort((left, right) => left.startTime.getTime() - right.startTime.getTime());

  return upcoming[0]?.startTime ?? null;
}
