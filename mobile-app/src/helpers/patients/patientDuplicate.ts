import { Q } from "@nozbe/watermelondb";

import { clinicDatabaseManager } from "@/database/ClinicDatabaseManager";
import type Patient from "@/database/models/Patient";
import {
  patientIdentityPhoneDigits,
  patientMatchesIdentity,
  type PatientIdentityFields,
} from "./patientIdentity";

export type { PatientIdentityFields };

export async function findDuplicatePatient(
  identity: PatientIdentityFields,
  excludePatientId?: string | null,
): Promise<Patient | null> {
  const database = clinicDatabaseManager.requireActive();
  const phoneDigits = patientIdentityPhoneDigits(identity);
  if (!phoneDigits) {
    return null;
  }

  const patients = await database
    .get<Patient>("patients")
    .query(Q.where("is_active", true))
    .fetch();

  return (
    patients.find(
      (patient) =>
        patient.id !== excludePatientId &&
        patientMatchesIdentity(patient, identity),
    ) ?? null
  );
}
