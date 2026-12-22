import type { Control, UseFormSetValue } from "react-hook-form";

import type { AddAppointmentFields } from "../../utils/buildInitialAddAppointmentFields";
import type {
  AppointmentLocationOption,
  AppointmentTypeOption,
} from "../../hooks/useAppointmentFormOptions";

export type AppointmentDetailsSelectedPatient = {
  displayName: string;
  countryCode?: string | null;
  phoneNumber?: string | null;
};

/** Fields the appointment details step actually reads from either creation workflow. */
export type AppointmentDetailsStepFormState = {
  control: Control<AddAppointmentFields>;
  setValue: UseFormSetValue<AddAppointmentFields>;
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

export type AppointmentDetailsStepProps = {
  formState: AppointmentDetailsStepFormState;
  onInputFocus?: () => void;
  onInputBlur?: () => void;
};
