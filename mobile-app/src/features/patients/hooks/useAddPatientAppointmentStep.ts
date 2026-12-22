import { useMemo } from "react";
import type { UseFormReturn } from "react-hook-form";

import { addPatientAppointmentBinding } from "../services/addPatientAppointmentBinding";
import type { AddPatientStep } from "../state/addPatientStore";
import type { AddPatientFields } from "../utils/addPatientForm.types";
import { useAddPatientAppointmentTimes } from "./useAddPatientAppointmentTimes";
import { useAddPatientDefaultLocation } from "./useAddPatientDefaultLocation";
import type { useAddPatientWatchedFields } from "./useAddPatientWatchedFields";
import { useDraftPatientCard } from "./useDraftPatientCard";

type AddPatientAppointmentStepInput = {
  form: UseFormReturn<AddPatientFields>;
  fields: ReturnType<typeof useAddPatientWatchedFields>;
  isPresented: boolean;
  step: AddPatientStep;
  editingPatientId: string | null;
};

/** Optional first-appointment step: options, default location, times and the draft patient card. */
export function useAddPatientAppointmentStep({
  form,
  fields,
  isPresented,
  step,
  editingPatientId,
}: AddPatientAppointmentStepInput) {
  const isActive = isPresented && step === "appointment" && fields.addAppointment;
  const options = addPatientAppointmentBinding.require().useAppointmentFormOptions({
    enabled: isActive,
    loadPatients: false,
  });
  useAddPatientDefaultLocation({ form, enabled: isActive, locations: options.locations });

  const selectedPatient = useDraftPatientCard({ ...fields, editingPatientId });
  const { setAppointmentDate, setStartTime, setEndTime } = useAddPatientAppointmentTimes(form);

  const appointmentFormState = useMemo(
    () => ({
      control: form.control,
      setValue: form.setValue,
      options,
      selectedPatient,
      setAppointmentDate,
      setStartTime,
      setEndTime,
      detailsValidationAttempted: false,
    }),
    [
      options,
      form.control,
      form.setValue,
      setAppointmentDate,
      setEndTime,
      setStartTime,
      selectedPatient,
    ],
  );

  return { appointmentFormState, selectedPatient };
}
