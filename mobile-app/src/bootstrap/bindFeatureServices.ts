import {
  AppointmentSearchDayGroup,
  AppointmentSearchResultItem,
  buildAppointmentSubjectFromPatient,
  combineDateAndTime,
  createAppointmentRecord,
  dayjsDateTimePattern,
  defaultAppointmentStart,
  getDefaultAppointmentDurationMinutes,
  getDefaultLocationId,
  resolveDefaultLocationId,
  toDayKey,
  useAddAppointmentStore,
  useAppointmentFormOptions,
} from "@/features/appointments";
import { loginWorkflowBinding } from "@/features/authentication";
import {
  addPatientAppointmentBinding,
  patientScheduleBinding,
} from "@/features/patients";

import { AddPatientAppointmentDetailsStep } from "./AddPatientAppointmentDetailsStep";
import { clearForcedApplicationData } from "./startup/clearForcedApplicationData";
import { prepareScheduleEntry } from "./startup/prepareScheduleEntry";

/** Binds the feature injection points. Must run before the first render. */
export function bindFeatureServices(): void {
  loginWorkflowBinding.bind({ clearForcedApplicationData, prepareScheduleEntry });
  addPatientAppointmentBinding.bind({
    useAppointmentFormOptions,
    defaultAppointmentStart,
    getDefaultAppointmentDurationMinutes,
    getDefaultLocationId,
    resolveDefaultLocationId,
    combineDateAndTime,
    buildAppointmentSubject: buildAppointmentSubjectFromPatient,
    createAppointment: createAppointmentRecord,
    AppointmentDetailsStep: AddPatientAppointmentDetailsStep,
  });
  patientScheduleBinding.bind({
    openAddAppointment: (patient) =>
      useAddAppointmentStore.getState().openWithPatient(patient),
    toDayKey,
    dayjsDateTimePattern,
    DayGroup: AppointmentSearchDayGroup,
    AppointmentListItem: AppointmentSearchResultItem,
  });
}
