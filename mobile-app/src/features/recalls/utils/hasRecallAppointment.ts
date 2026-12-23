export function hasRecallAppointment(
  appointmentId: string | null | undefined,
): boolean {
  return Boolean(appointmentId?.trim());
}
