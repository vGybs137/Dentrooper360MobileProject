import { useDatabase } from "@nozbe/watermelondb/react";
import type { UseFormReturn } from "react-hook-form";
import { Alert } from "react-native";

import type { Patient } from "@/core/database";
import { useAuthUser } from "@/core/security";
import { requestSync } from "@/core/sync";
import { t } from "@/localization";

import type { AddPatientAppointmentSubjectPatient } from "../services/addPatientAppointmentBinding";
import { saveAddPatientForm } from "../services/saveAddPatientForm";
import { useAddPatientStore } from "../state/addPatientStore";
import type { AddPatientFields } from "../utils/addPatientForm.types";
import { createAddPatientSubmitChecks } from "../utils/createAddPatientSubmitChecks";
import { birthDateFromAge } from "../utils/birthDateFromAge";
import { parseAgeInput } from "../utils/parseAgeInput";

type AddPatientSubmitInput = {
  form: UseFormReturn<AddPatientFields>;
  isEditing: boolean;
  editingPatientId: string | null;
  isSubmitting: boolean;
  subjectPatient: AddPatientAppointmentSubjectPatient;
  setIsSubmitting: (value: boolean) => void;
  setSubmitError: (value: string | null) => void;
  setEssentialsValidationAttempted: (value: boolean) => void;
  setDuplicatePatient: (value: Patient | null) => void;
};

/** Validates, saves the patient (and optional appointment), syncs and closes the sheet. */
export function useAddPatientSubmit({
  isSubmitting,
  subjectPatient,
  setIsSubmitting,
  ...checks
}: AddPatientSubmitInput) {
  const { form, isEditing, editingPatientId, setSubmitError } = checks;
  const database = useDatabase();
  const user = useAuthUser();
  const requestClose = useAddPatientStore((state) => state.requestClose);
  const isBlocked = createAddPatientSubmitChecks(checks);

  return form.handleSubmit(async (data) => {
    if (isSubmitting || (await isBlocked(data))) {
      return;
    }

    setIsSubmitting(true);
    setSubmitError(null);

    const parsedAge = parseAgeInput(data.age);
    const birthDate = parsedAge == null ? null : birthDateFromAge(parsedAge);

    try {
      await saveAddPatientForm(database, {
        data,
        birthDate,
        editingPatientId,
        providerId: user?.id,
        subjectPatient,
      });
      requestSync();
      requestClose();
    } catch (error) {
      Alert.alert(
        isEditing
          ? t("patients:form.error.unableUpdate")
          : t("patients:form.error.unableAdd"),
        error instanceof Error
          ? error.message
          : t("errors:generic.pleaseTryAgain"),
      );
    } finally {
      setIsSubmitting(false);
    }
  });
}
