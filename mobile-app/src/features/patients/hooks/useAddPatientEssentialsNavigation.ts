import { useCallback } from "react";
import type { UseFormReturn } from "react-hook-form";

import type { Patient } from "@/core/database";

import { ADD_PATIENT_ESSENTIALS_FIELDS } from "../constants/addPatientForm.constants";
import {
  findDuplicatePatient,
  type PatientIdentityFields,
} from "../services/patientDuplicate";
import { useAddPatientStore } from "../state/addPatientStore";
import type { AddPatientFields } from "../utils/addPatientForm.types";

type AddPatientEssentialsNavigationInput = Partial<PatientIdentityFields> & {
  form: UseFormReturn<AddPatientFields>;
  isEditing: boolean;
  setSubmitError: (value: string | null) => void;
  setEssentialsValidationAttempted: (value: boolean) => void;
  setDuplicatePatient: (value: Patient | null) => void;
};

/** Step navigation; leaving the essentials step requires valid, non-duplicate essentials. */
export function useAddPatientEssentialsNavigation({
  form,
  isEditing,
  firstName,
  fatherName,
  lastName,
  countryCode,
  phoneNumber,
  setSubmitError,
  setEssentialsValidationAttempted,
  setDuplicatePatient,
}: AddPatientEssentialsNavigationInput) {
  const storeGoNext = useAddPatientStore((state) => state.goNext);
  const storeGoBack = useAddPatientStore((state) => state.goBack);

  const validateEssentials = useCallback(async () => {
    setEssentialsValidationAttempted(true);

    const fieldsValid = await form.trigger([...ADD_PATIENT_ESSENTIALS_FIELDS]);
    if (!fieldsValid) {
      return false;
    }

    if (isEditing) {
      return true;
    }

    const match = await findDuplicatePatient({
      firstName: firstName ?? "",
      fatherName: fatherName ?? "",
      lastName: lastName ?? "",
      countryCode: countryCode ?? "",
      phoneNumber: phoneNumber ?? "",
    });

    setDuplicatePatient(match ?? null);
    return !match;
  }, [
    countryCode,
    fatherName,
    firstName,
    form,
    isEditing,
    lastName,
    phoneNumber,
    setDuplicatePatient,
    setEssentialsValidationAttempted,
  ]);

  const goNext = useCallback(async () => {
    const valid = await validateEssentials();
    setSubmitError(null);
    if (valid) {
      storeGoNext();
    }
  }, [setSubmitError, storeGoNext, validateEssentials]);

  const goBack = useCallback(() => {
    setSubmitError(null);
    storeGoBack();
  }, [setSubmitError, storeGoBack]);

  return { goNext, goBack };
}
