/**
 * Public appointments feature surface: schedule and appointment screens, the
 * add-appointment sheet, schedule cache warm-up, schedule preferences and
 * calendar dates used by recalls and settings, and the appointment
 * capabilities bootstrap binds into the patients feature ports.
 */

export { AddAppointmentDetailsStep } from "./components/add-appointment/AddAppointmentDetailsStep";
export { AddAppointmentSheet } from "./components/add-appointment/AddAppointmentSheet";
export { AppointmentSearchDayGroup } from "./components/appointment-search/AppointmentSearchDayGroup";
export { AppointmentSearchResultItem } from "./components/appointment-search/AppointmentSearchResultItem";
export { ScheduleDrawerContent } from "./components/ScheduleDrawerContent";
export { useAppointmentFormOptions } from "./hooks/useAppointmentFormOptions";
export { AppointmentDetailsScreen } from "./screens/AppointmentDetailsScreen";
export { AppointmentSearchScreen } from "./screens/AppointmentSearchScreen";
export { ScheduleCalendarViews } from "./screens/ScheduleCalendarViews";
export { defaultAppointmentStart } from "./services/createAppointment";
export { createAppointmentRecord } from "./services/createAppointmentRecord";
export {
  clearScheduleAppointmentsPrefetch,
  prepareScheduleAppointments,
} from "./services/prefetchScheduleAppointments";
export { useAddAppointmentStore } from "./state/addAppointmentStore";
export {
  DEFAULT_APPOINTMENT_DURATION_OPTIONS,
  getDefaultAppointmentDurationMinutes,
  getDefaultLocationId,
  resolveDefaultLocationId,
  useDefaultLocationId,
  useSchedulePreferencesStore,
  useWeekStartsOn,
  type DefaultAppointmentDurationMinutes,
  type DefaultCalendarView,
  type HourFormat,
} from "./state/schedulePreferencesStore";
export {
  applyScheduleViewPreference,
  setScheduleViewMode,
} from "./state/scheduleViewModeStore";
export { combineDateAndTime } from "./utils/appointmentDate";
export { buildAppointmentSubjectFromPatient } from "./utils/appointmentSubject";
export {
  addDays,
  parseDayKey,
  toDayKey,
  todayCalendarDate,
  toLocalDate,
  weekStartDayKey,
  type WeekdayIndex,
} from "./utils/calendar";
