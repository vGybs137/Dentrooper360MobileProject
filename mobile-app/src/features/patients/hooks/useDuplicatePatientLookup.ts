import { useEffect } from "react";

import type { Patient } from "@/core/database";

import {
  findDuplicatePatient,
  type PatientIdentityFields,
} from "../services/patientDuplicate";
import { hasRequiredPatientEssentials } from "../utils/hasRequiredPatientEssentials";

type DuplicatePatientLookupInput = Partial<PatientIdentityFields> & {
  isPresented: boolean;
  isEditing: boolean;
  setDuplicatePatient: (value: Patient | null) => void;
};

/** Live duplicate lookup while a new patient's essentials are being typed. */
export function useDuplicatePatientLookup({
  isPresented,
  isEditing,
  firstName,
  fatherName,
  lastName,
  countryCode,
  phoneNumber,
  setDuplicatePatient,
}: DuplicatePatientLookupInput) {
  useEffect(() => {
    if (!isPresented || isEditing) {
      setDuplicatePatient(null);
      return;
    }

    const identity = {
      firstName: firstName ?? "",
      fatherName: fatherName ?? "",
      lastName: lastName ?? "",
      countryCode: countryCode ?? "",
      phoneNumber: phoneNumber ?? "",
    };

    if (!hasRequiredPatientEssentials(identity)) {
      setDuplicatePatient(null);
      return;
    }

    let cancelled = false;

    void findDuplicatePatient(identity)
      .then((match) => {
        if (!cancelled) {
          setDuplicatePatient(match);
        }
      })
      .catch(() => {
        if (!cancelled) {
          setDuplicatePatient(null);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [
    countryCode,
    fatherName,
    firstName,
    isEditing,
    isPresented,
    lastName,
    phoneNumber,
    setDuplicatePatient,
  ]);
}
