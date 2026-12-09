import { useDatabase } from "@nozbe/watermelondb/react";
import { useCallback, useDeferredValue, useMemo, useSyncExternalStore } from "react";

import {
  patientMatchesSearch,
  type PatientCardData,
} from "@/helpers/patients/patientDisplay";
import {
  EMPTY_PATIENT_LIST_KPIS,
  type PatientListKpis,
} from "@/helpers/patients/patientKpis";

import {
  EMPTY_ACTIVE_PATIENTS_SNAPSHOT,
  getActivePatientsSnapshot,
  subscribeActivePatients,
} from "./activePatientsStore";
import { sortPatients, type PatientSort } from "./patientListSnapshot";

const EMPTY_PATIENTS: PatientCardData[] = [];

function getServerSnapshot() {
  return EMPTY_ACTIVE_PATIENTS_SNAPSHOT;
}

type UseActivePatientsOptions = {
  /** When false, skip exposing the shared list (e.g. sheet closed). */
  enabled?: boolean;
  sortBy?: PatientSort;
};

/** Active patients from the shared clinic observer, optionally filtered and sorted. */
export function useActivePatients(
  search = "",
  { enabled = true, sortBy = "name" }: UseActivePatientsOptions = {},
) {
  const database = useDatabase();
  const deferredSearch = useDeferredValue(search);
  const subscribe = useCallback(
    (listener: () => void) => subscribeActivePatients(database, listener),
    [database],
  );
  const getSnapshot = useCallback(
    () => getActivePatientsSnapshot(database),
    [database],
  );
  const snapshot = useSyncExternalStore(
    subscribe,
    getSnapshot,
    getServerSnapshot,
  );

  const orderedPatients = useMemo(() => {
    if (!enabled) {
      return EMPTY_PATIENTS;
    }

    if (sortBy === "name") {
      return snapshot.patients;
    }

    return sortPatients(snapshot.patients, sortBy);
  }, [enabled, snapshot.patients, sortBy]);

  const filteredPatients = useMemo(() => {
    if (!enabled) {
      return EMPTY_PATIENTS;
    }

    return orderedPatients.filter((patient) =>
      patientMatchesSearch(patient, deferredSearch),
    );
  }, [deferredSearch, enabled, orderedPatients]);

  const kpis: PatientListKpis = enabled
    ? snapshot.kpis
    : EMPTY_PATIENT_LIST_KPIS;

  return {
    patients: filteredPatients,
    allPatients: orderedPatients,
    kpis,
    isLoading: enabled ? snapshot.isLoading : false,
    error: enabled ? snapshot.error : null,
  };
}
