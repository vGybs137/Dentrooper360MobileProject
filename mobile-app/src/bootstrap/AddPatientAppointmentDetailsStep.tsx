import {
  AddAppointmentDetailsStep,
  toAppointmentDetailsStepFormState,
} from "@/features/appointments";
import type { AddPatientAppointmentDetailsStepProps } from "@/features/patients";

/** Adapts the appointments details step to the patients port form-state contract. */
export function AddPatientAppointmentDetailsStep({
  formState,
  onInputFocus,
  onInputBlur,
}: AddPatientAppointmentDetailsStepProps) {
  return (
    <AddAppointmentDetailsStep
      formState={toAppointmentDetailsStepFormState(formState)}
      onInputBlur={onInputBlur}
      onInputFocus={onInputFocus}
    />
  );
}
