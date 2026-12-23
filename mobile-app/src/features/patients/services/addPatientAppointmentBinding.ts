import type { Database } from "@nozbe/watermelondb";
import type { ComponentType } from "react";
import type { Control, UseFormSetValue } from "react-hook-form";

import type { AddPatientFields } from "../utils/addPatientForm.types";

export type AddPatientAppointmentOptions = {
  locations: readonly { id: string; name: string }[];
  types: readonly { id: string; name: string; color: string | null }[];
};

export type AddPatientAppointmentSubjectPatient = {
  displayName: string;
  countryCode?: string | null;
  phoneNumber?: string | null;
};

export type AddPatientAppointmentFields = {
  providerId: string;
  patientId: string;
  typeId: string | null;
  locationId: string;
  subject: string;
  description: string | null;
  startTime: Date;
  endTime: Date;
};

export type AddPatientAppointmentDetailsFormState = {
  control: Control<AddPatientFields>;
  setValue: UseFormSetValue<AddPatientFields>;
  options: {
    types: readonly { id: string; name: string; color: string | null }[];
    locations: readonly { id: string; name: string }[];
  };
  selectedPatient: AddPatientAppointmentSubjectPatient | null;
  setAppointmentDate: (date: Date) => void;
  setStartTime: (time: Date) => void;
  setEndTime: (time: Date) => void;
  detailsValidationAttempted: boolean;
};

export type AddPatientAppointmentDetailsStepProps = {
  formState: AddPatientAppointmentDetailsFormState;
  onInputFocus?: () => void;
  onInputBlur?: () => void;
};

export type AddPatientAppointmentPort = {
  useAppointmentFormOptions: (options: {
    enabled: boolean;
    loadPatients: boolean;
  }) => AddPatientAppointmentOptions;
  defaultAppointmentStart: () => Date;
  getDefaultAppointmentDurationMinutes: () => number;
  getDefaultLocationId: () => string | null;
  resolveDefaultLocationId: (availableIds: readonly string[]) => string | null;
  combineDateAndTime: (date: Date, time: Date) => Date;
  buildAppointmentSubject: (patient: AddPatientAppointmentSubjectPatient) => string;
  /** Creates the appointment record. Must run inside the caller's `database.write` block. */
  createAppointment: (
    database: Database,
    fields: AddPatientAppointmentFields,
  ) => Promise<unknown>;
  AppointmentDetailsStep: ComponentType<AddPatientAppointmentDetailsStepProps>;
};

let boundPort: AddPatientAppointmentPort | null = null;

/**
 * Appointment operations the add-patient workflow composes. Bootstrap binds them
 * before the first render, so patients never imports the appointments feature.
 */
export const addPatientAppointmentBinding = {
  bind(port: AddPatientAppointmentPort): void {
    boundPort = port;
  },
  require(): AddPatientAppointmentPort {
    if (!boundPort) {
      throw new Error(
        "Add-patient appointment operations are not bound. Bootstrap must bind them before the add-patient sheet mounts.",
      );
    }
    return boundPort;
  },
};
