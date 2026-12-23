import { Q } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, useState } from "react";

import type { Patient } from "@/core/database";
import { mapPatientToCardData } from "../utils/mapPatientToCardData";
import type { PatientCardData } from "../utils/patientCardData.types";
import { patientMatchesSearch } from "../utils/patientMatchesSearch";
import { patientSuggestionLikePatterns } from "../utils/patientSuggestionQuery";
import { PATIENT_SUGGESTION_CANDIDATE_LIMIT } from "../utils/patientSuggestionQuery.constants";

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
  const patterns = patientSuggestionLikePatterns(search);
  const canQuery = enabled && patterns.length > 0;
  const [prevCanQuery, setPrevCanQuery] = useState(canQuery);
  if (prevCanQuery !== canQuery) {
    setPrevCanQuery(canQuery);
    if (!canQuery) {
      setPatients(EMPTY_PATIENTS);
    }
  }

  useEffect(() => {
    const queryPatterns = patientSuggestionLikePatterns(search);
    if (!enabled || queryPatterns.length === 0) {
      return;
    }

    let cancelled = false;
    const clauses = queryPatterns.flatMap((pattern) => [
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
