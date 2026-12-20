import { Q } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, useState } from "react";

import type Patient from "@/core/database/models/Patient";
import {
  mapPatientToCardData,
  patientMatchesSearch,
  type PatientCardData,
} from "@/helpers/patients/patientDisplay";
import {
  PATIENT_SUGGESTION_CANDIDATE_LIMIT,
  patientSuggestionLikePatterns,
} from "@/helpers/patients/patientSuggestionQuery";

const EMPTY_PATIENTS: PatientCardData[] = [];

/**
 * Bounded patient typeahead. Does not observe the full active-patient table.
 */
export function usePatientSuggestions(
  search: string,
  { enabled = true, limit }: { enabled?: boolean; limit: number },
) {
  const database = useDatabase();
  const [patients, setPatients] = useState<PatientCardData[]>(EMPTY_PATIENTS);

  useEffect(() => {
    if (!enabled) {
      setPatients(EMPTY_PATIENTS);
      return;
    }

    const patterns = patientSuggestionLikePatterns(search);
    if (patterns.length === 0) {
      setPatients(EMPTY_PATIENTS);
      return;
    }

    let cancelled = false;
    const clauses = patterns.flatMap((pattern) => [
      Q.where("first_name", Q.like(pattern)),
      Q.where("father_name", Q.like(pattern)),
      Q.where("last_name", Q.like(pattern)),
      Q.where("phone_number", Q.like(pattern)),
    ]);

    void database
      .get<Patient>("patients")
      .query(
        Q.where("is_active", true),
        Q.or(...clauses),
        Q.take(PATIENT_SUGGESTION_CANDIDATE_LIMIT),
      )
      .fetch()
      .then((records) => {
        if (cancelled) {
          return;
        }

        setPatients(
          records
            .map((patient) => mapPatientToCardData(patient))
            .filter((patient) => patientMatchesSearch(patient, search))
            .slice(0, limit),
        );
      })
      .catch(() => {
        if (!cancelled) {
          setPatients(EMPTY_PATIENTS);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [database, enabled, limit, search]);

  return { patients };
}
