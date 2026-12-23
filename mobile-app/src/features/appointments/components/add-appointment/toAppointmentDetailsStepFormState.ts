import type { Control, FieldValues, UseFormSetValue } from "react-hook-form";

import type {
  AppointmentDetailsSelectedPatient,
  AppointmentDetailsStepFormState,
} from "./appointmentDetailsStep.types";
import type {
  AppointmentLocationOption,
  AppointmentTypeOption,
} from "../../hooks/useAppointmentFormOptions";

export type AppointmentDetailsSharedFields = FieldValues & {
  subject: string;
  typeId: string;
  locationId: string;
  startTime: Date;
  endTime: Date;
  description: string;
};

export type AppointmentDetailsStepFormStateInput<
  TFieldValues extends AppointmentDetailsSharedFields,
> = {
  control: Control<TFieldValues>;
  setValue: UseFormSetValue<TFieldValues>;
  options: {
    types: readonly AppointmentTypeOption[];
    locations: readonly AppointmentLocationOption[];
  };
  selectedPatient: AppointmentDetailsSelectedPatient | null;
  setAppointmentDate: (date: Date) => void;
  setStartTime: (time: Date) => void;
  setEndTime: (time: Date) => void;
  detailsValidationAttempted: boolean;
};

/**
 * React Hook Form `Control` is invariant in `TFieldValues`. Both creation
 * workflows supply a control whose watched appointment paths exist, so this
 * adapter asserts only the invariant control/setValue pair after the remaining
 * fields have been checked structurally.
 */
export function toAppointmentDetailsStepFormState<
  TFieldValues extends AppointmentDetailsSharedFields,
>(
  formState: AppointmentDetailsStepFormStateInput<TFieldValues>,
): AppointmentDetailsStepFormState {
  return formState as unknown as AppointmentDetailsStepFormState;
}
