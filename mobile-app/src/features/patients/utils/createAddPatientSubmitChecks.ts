import type { UseFormReturn } from "react-hook-form";

import type { Patient } from "@/core/database";

import { ADD_PATIENT_ESSENTIALS_FIELDS } from "../constants/addPatientForm.constants";
import { findDuplicatePatient } from "../services/patientDuplicate";
import { addPatientAppointmentError } from "./addPatientAppointmentError";
import type { AddPatientFields } from "./addPatientForm.types";
import { hasRequiredPatientEssentials } from "./hasRequiredPatientEssentials";

type AddPatientSubmitChecksInput = {
  form: UseFormReturn<AddPatientFields>;
  isEditing: boolean;
  editingPatientId: string | null;
  setSubmitError: (value: string | null) => void;
  setEssentialsValidationAttempted: (value: boolean) => void;
  setDuplicatePatient: (value: Patient | null) => void;
};

/** Pre-save checks; resolves true (after surfacing the reason) when the submit must stop. */
export function createAddPatientSubmitChecks({
  form,
  isEditing,
  editingPatientId,
  setSubmitError,
  setEssentialsValidationAttempted,
  setDuplicatePatient,
}: AddPatientSubmitChecksInput) {
  return async (data: AddPatientFields): Promise<boolean> => {
    if (!hasRequiredPatientEssentials(data)) {
      setEssentialsValidationAttempted(true);
      await form.trigger([...ADD_PATIENT_ESSENTIALS_FIELDS]);
      setSubmitError(null);
      return true;
    }

    const appointmentError = addPatientAppointmentError(data);
    if (appointmentError) {
      setSubmitError(appointmentError);
      return true;
    }

    if (isEditing) {
      return false;
    }
    const match = await findDuplicatePatient(data, editingPatientId);
    if (match) {
      setDuplicatePatient(match);
      setEssentialsValidationAttempted(true);
      return true;
    }
    return false;
  };
}
