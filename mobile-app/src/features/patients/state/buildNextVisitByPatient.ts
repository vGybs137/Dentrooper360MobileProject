/** Earliest upcoming start time per patient id. */
export function buildNextVisitByPatient(
  appointments: readonly { patientId: string | null; startTime: Date }[],
): Map<string, Date> {
  const nextByPatient = new Map<string, Date>();

  for (const appointment of appointments) {
    const patientId = appointment.patientId;
    if (!patientId) {
      continue;
    }

    const existing = nextByPatient.get(patientId);
    if (!existing || appointment.startTime < existing) {
      nextByPatient.set(patientId, appointment.startTime);
    }
  }

  return nextByPatient;
}
