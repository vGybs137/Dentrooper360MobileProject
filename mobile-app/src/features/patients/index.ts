/**
 * Public patients feature surface: patient screens, the add-patient sheet,
 * patient selection and display used by appointments, payments, recalls and
 * settings, and the ports bootstrap binds so patient screens can compose
 * appointment capabilities.
 */

export {
  AddPatientSheet,
  type AddPatientSheetProps,
} from "./components/add-patient/AddPatientSheet";
export {
  PatientOverviewTab,
  type PatientOverviewField,
} from "./components/patient-details/PatientOverviewTab";
export { PatientCard } from "./components/PatientCard";
export {
  DEFAULT_PATIENT_COUNTRY_CODE,
  PATIENT_COUNTRY_CODE_OPTIONS,
} from "./constants/patientForm.constants";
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
  type AddPatientAppointmentDetailsStepProps,
  type AddPatientAppointmentPort,
} from "./services/addPatientAppointmentBinding";
export {
  patientScheduleBinding,
  type PatientSchedulePort,
} from "./services/patientScheduleBinding";
export { ActivePatientsProvider } from "./state/ActivePatientsProvider";
export {
  useAddPatientEditingId,
  useAddPatientIsPresented,
  useAddPatientPresentKey,
  useAddPatientStep,
  useAddPatientStore,
  type AddPatientStep,
} from "./state/addPatientStore";
export {
  getDefaultPatientCountryCode,
  useDefaultPatientCountryCode,
  usePatientPreferencesHasHydrated,
  usePatientPreferencesStore,
} from "./state/patientPreferencesStore";
export { applyPatientNameToQuickAdd } from "./utils/applyPatientNameToQuickAdd";
export { derivePatientSuggestionQuery } from "./utils/derivePatientSuggestionQuery";
export { formatPatientName } from "./utils/formatPatientName";
export { formatPatientPhone } from "./utils/formatPatientPhone";
export { mapPatientToCardData } from "./utils/mapPatientToCardData";
export { openPatientWhatsApp } from "./utils/openPatientWhatsApp";
export type { PatientCardData } from "./utils/patientCardData.types";
export { patientMatchesSearch } from "./utils/patientMatchesSearch";
export { patientPhoneDigits } from "./utils/patientPhoneDigits";
export { patientStillSelectedInText } from "./utils/patientStillSelectedInText";
