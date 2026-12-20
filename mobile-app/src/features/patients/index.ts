/**
 * Public patients feature surface: patient screens, the add-patient sheet,
 * patient selection and display used by appointments, payments, recalls and
 * settings, and the ports bootstrap binds so patient screens can compose
 * appointment capabilities.
 */

export { AddPatientSheet } from "./components/add-patient/AddPatientSheet";
export {
  PatientOverviewTab,
  type PatientOverviewField,
} from "./components/patient-details/PatientOverviewTab";
export { PatientCard } from "./components/PatientCard";
export {
  DEFAULT_PATIENT_COUNTRY_CODE,
  PATIENT_COUNTRY_CODE_OPTIONS,
} from "./constants/patientForm";
export { useActivePatients } from "./hooks/useActivePatients";
export {
  snapshotPatient,
  type PatientDetailsData,
} from "./hooks/usePatientDetails";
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
export { usePatientPreferencesStore } from "./state/patientPreferencesStore";
export {
  applyPatientNameToQuickAdd,
  derivePatientSuggestionQuery,
  patientStillSelectedInText,
} from "./utils/monthQuickAddPatientSuggestions";
export { openPatientWhatsApp, patientPhoneDigits } from "./utils/patientContact";
export {
  formatPatientName,
  formatPatientPhone,
  mapPatientToCardData,
  patientMatchesSearch,
  type PatientCardData,
} from "./utils/patientDisplay";
