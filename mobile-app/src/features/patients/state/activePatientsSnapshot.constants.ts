import type { PatientCardData } from "../utils/patientCardData.types";
import type { PatientListKpis } from "../utils/patientKpis";
import { EMPTY_PATIENT_LIST_KPIS } from "../utils/patientKpis.constants";

export type ActivePatientsSnapshot = {
  patients: PatientCardData[];
  kpis: PatientListKpis;
  isLoading: boolean;
  error: Error | null;
};

export const EMPTY_PATIENTS: PatientCardData[] = [];

export const EMPTY_ACTIVE_PATIENTS_SNAPSHOT: ActivePatientsSnapshot = {
  patients: EMPTY_PATIENTS,
  kpis: EMPTY_PATIENT_LIST_KPIS,
  isLoading: true,
  error: null,
};
