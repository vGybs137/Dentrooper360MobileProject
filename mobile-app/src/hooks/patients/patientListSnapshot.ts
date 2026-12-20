import type Appointment from "@/core/database/models/Appointment";
import type Patient from "@/core/database/models/Patient";
import {
  formatNextVisitLabel,
  mapPatientToCardData,
  type PatientCardData,
} from "@/helpers/patients/patientDisplay";

export type PatientSort = "name" | "fileDate";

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

function comparePatients(a: PatientCardData, b: PatientCardData): number {
  const aTime = a.fileDate?.getTime() ?? Number.NEGATIVE_INFINITY;
  const bTime = b.fileDate?.getTime() ?? Number.NEGATIVE_INFINITY;

  if (aTime !== bTime) {
    return bTime - aTime;
  }

  return a.displayName.localeCompare(b.displayName);
}

export function sortPatients(
  patients: readonly PatientCardData[],
  sortBy: PatientSort,
): PatientCardData[] {
  if (sortBy === "fileDate") {
    return [...patients].sort(comparePatients);
  }

  return [...patients].sort((a, b) =>
    a.displayName.localeCompare(b.displayName),
  );
}

export function mapPatientsWithNextVisit(
  records: readonly Patient[],
  nextByPatient: ReadonlyMap<string, Date>,
  sortBy: PatientSort,
): PatientCardData[] {
  return sortPatients(
    records.map((patient) =>
      mapPatientToCardData(
        patient,
        formatNextVisitLabel(nextByPatient.get(patient.id) ?? null),
      ),
    ),
    sortBy,
  );
}

export type UpcomingAppointment = Pick<Appointment, "patientId" | "startTime">;
