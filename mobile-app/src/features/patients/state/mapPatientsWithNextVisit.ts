import type { Patient } from "@/core/database";

import { formatNextVisitLabel } from "../utils/formatNextVisitLabel";
import { mapPatientToCardData } from "../utils/mapPatientToCardData";
import type { PatientCardData } from "../utils/patientCardData.types";

import { sortPatients, type PatientSort } from "./sortPatients";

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
