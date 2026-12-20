import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, useMemo, useState } from "react";
import { useForm, type UseFormReturn } from "react-hook-form";

import type { Patient } from "@/core/database";
import { t } from "@/localization";

import {
  useAddPatientEditingId,
  useAddPatientIsPresented,
  useAddPatientStep,
  useAddPatientStore,
} from "../state/addPatientStore";
import { addPatientFieldsFromRecord } from "../utils/addPatientFieldsFromRecord";
import { addPatientFormGates } from "../utils/addPatientFormGates";
import type { AddPatientFields } from "../utils/addPatientForm.types";
import { buildAddPatientDefaultValues } from "../utils/buildAddPatientDefaultValues";
import { formatPatientName } from "../utils/patientDisplay";
import { useAddPatientAppointmentStep } from "./useAddPatientAppointmentStep";
import { useAddPatientEssentialsNavigation } from "./useAddPatientEssentialsNavigation";
import { useAddPatientSubmit } from "./useAddPatientSubmit";
import { useAddPatientWatchedFields } from "./useAddPatientWatchedFields";
import { useDuplicatePatientLookup } from "./useDuplicatePatientLookup";

type AddPatientSheetStatusInput = {
  form: UseFormReturn<AddPatientFields>;
  fields: ReturnType<typeof useAddPatientWatchedFields>;
  isPresented: boolean;
  isEditing: boolean;
  editingPatientId: string | null;
};

/** Sheet status; resets on presentation and loads the stored patient in edit mode. */
function useAddPatientSheetStatus({ form, fields, isPresented, isEditing, editingPatientId }: AddPatientSheetStatusInput) {
  const database = useDatabase();
  const [isLoadingPatient, setIsLoadingPatient] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [duplicatePatient, setDuplicatePatient] = useState<Patient | null>(null);
  const [essentialsValidationAttempted, setEssentialsValidationAttempted] =
    useState(false);

  useDuplicatePatientLookup({ ...fields, isPresented, isEditing, setDuplicatePatient });

  useEffect(() => {
    if (!isPresented) {
      setIsSubmitting(false);
      return;
    }

    setSubmitError(null);
    setEssentialsValidationAttempted(false);
    setDuplicatePatient(null);

    if (!editingPatientId) {
      form.reset(buildAddPatientDefaultValues());
      return;
    }

    let cancelled = false;
    setIsLoadingPatient(true);

    void (async () => {
      try {
        const record = await database.get<Patient>("patients").find(editingPatientId);
        if (!cancelled) {
          form.reset(addPatientFieldsFromRecord(record));
        }
      } catch {
        if (!cancelled) {
          setSubmitError(t("patients:form.error.load"));
        }
      } finally {
        if (!cancelled) {
          setIsLoadingPatient(false);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [editingPatientId, form, isPresented]);

  return {
    status: { isLoadingPatient, duplicatePatient, essentialsValidationAttempted, isSubmitting, submitError },
    setters: { setIsSubmitting, setSubmitError, setEssentialsValidationAttempted, setDuplicatePatient },
  };
}

/** Add/edit patient sheet state: composes status, the appointment step, step navigation and submit. */
export function useAddPatientForm() {
  const isPresented = useAddPatientIsPresented();
  const step = useAddPatientStep();
  const editingPatientId = useAddPatientEditingId();
  const requestClose = useAddPatientStore((state) => state.requestClose);
  const isEditing = Boolean(editingPatientId);

  const form = useForm<AddPatientFields>({
    defaultValues: buildAddPatientDefaultValues(),
    mode: "onTouched",
  });
  const fields = useAddPatientWatchedFields(form.control);

  const { status, setters } = useAddPatientSheetStatus({
    form,
    fields,
    isPresented,
    isEditing,
    editingPatientId,
  });
  const { appointmentFormState, selectedPatient } = useAddPatientAppointmentStep({
    form,
    fields,
    isPresented,
    step,
    editingPatientId,
  });
  const { goNext, goBack } = useAddPatientEssentialsNavigation({
    ...fields,
    ...setters,
    form,
    isEditing,
  });
  const submit = useAddPatientSubmit({
    ...setters,
    form,
    isEditing,
    editingPatientId,
    isSubmitting: status.isSubmitting,
    subjectPatient: selectedPatient,
  });
  const { duplicatePatient } = status;
  const duplicatePatientName = useMemo(
    () => (duplicatePatient ? formatPatientName(duplicatePatient) : null),
    [duplicatePatient],
  );

  return {
    form,
    control: form.control,
    setValue: form.setValue,
    step,
    isEditing,
    ...status,
    duplicatePatientName,
    appointmentFormState,
    ...addPatientFormGates({
      fields,
      isEditing,
      isSubmitting: status.isSubmitting,
      hasDuplicate: Boolean(duplicatePatient),
    }),
    goNext,
    goBack,
    submit,
    requestClose,
  };
}

export type AddPatientFormState = ReturnType<typeof useAddPatientForm>;
