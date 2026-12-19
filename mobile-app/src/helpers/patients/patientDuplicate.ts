import { Q } from "@nozbe/watermelondb";

import type Patient from "@/database/models/Patient";
import {
  assertClinicExecutionContext,
  captureClinicExecutionContext,
  type ClinicExecutionContext,
} from "@/session/clinicExecutionContext";
import {
  patientIdentityPhoneDigits,
  patientMatchesIdentity,
  type PatientIdentityFields,
} from "./patientIdentity";

export type { PatientIdentityFields };

export async function findDuplicatePatient(
  identity: PatientIdentityFields,
  excludePatientId?: string | null,
  context?: ClinicExecutionContext,
): Promise<Patient | null> {
  const phoneDigits = patientIdentityPhoneDigits(identity);
  if (!phoneDigits) {
    return null;
  }

  const execution = context ?? captureClinicExecutionContext();
  const patients = await execution.database
    .get<Patient>("patients")
    .query(Q.where("is_active", true))
    .fetch();
  assertClinicExecutionContext(execution);

  return (
    patients.find(
      (patient) =>
        patient.id !== excludePatientId &&
        patientMatchesIdentity(patient, identity),
    ) ?? null
  );
}
