/**
 * Public patients feature surface: patient screens, the add-patient sheet,
 * patient selection and display used by appointments, and the ports bootstrap
 * binds so patient screens can compose appointment capabilities.
 */

export { AddPatientSheet } from "./components/add-patient/AddPatientSheet";
export { PatientCard } from "./components/PatientCard";
export { DEFAULT_PATIENT_COUNTRY_CODE } from "./constants/patientForm";
export { useActivePatients } from "./hooks/useActivePatients";
export { usePatientSuggestions } from "./hooks/usePatientSuggestions";
export { PatientDetailsScreen } from "./screens/PatientDetailsScreen";
export { PatientSearchScreen } from "./screens/PatientSearchScreen";
export { PatientsListScreen } from "./screens/PatientsListScreen";
export {
  addPatientAppointmentBinding,
  type AddPatientAppointmentPort,
} from "./services/addPatientAppointmentBinding";
export {
  patientScheduleBinding,
  type PatientSchedulePort,
} from "./services/patientScheduleBinding";
export { ActivePatientsProvider } from "./state/ActivePatientsProvider";
export {
  applyPatientNameToQuickAdd,
  derivePatientSuggestionQuery,
  patientStillSelectedInText,
} from "./utils/monthQuickAddPatientSuggestions";
export {
  formatPatientName,
  formatPatientPhone,
  mapPatientToCardData,
  type PatientCardData,
} from "./utils/patientDisplay";
