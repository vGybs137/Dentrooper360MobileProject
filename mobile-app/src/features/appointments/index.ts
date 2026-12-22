/**
 * Public appointments feature surface: schedule and appointment screens, the
 * add-appointment sheet, schedule cache warm-up, schedule preferences and
 * calendar dates used by recalls and settings, and the appointment
 * capabilities bootstrap binds into the patients feature ports.
 */

export { AddAppointmentDetailsStep } from "./components/add-appointment/AddAppointmentDetailsStep";
export { toAppointmentDetailsStepFormState } from "./components/add-appointment/toAppointmentDetailsStepFormState";
export {
  AddAppointmentSheet,
  type AddAppointmentSheetProps,
} from "./components/add-appointment/AddAppointmentSheet";
export { AppointmentSearchDayGroup } from "./components/appointment-search/AppointmentSearchDayGroup";
export { AppointmentSearchResultItem } from "./components/appointment-search/AppointmentSearchResultItem";
export { ScheduleDrawerContent } from "./components/ScheduleDrawerContent";
export { useAppointmentFormOptions } from "./hooks/useAppointmentFormOptions";
export { AppointmentDetailsScreen } from "./screens/AppointmentDetailsScreen";
export { AppointmentSearchScreen } from "./screens/AppointmentSearchScreen";
export { ScheduleCalendarViews } from "./screens/ScheduleCalendarViews";
export { defaultAppointmentStart } from "./services/defaultAppointmentStart";
export { createAppointmentRecord } from "./services/createAppointmentRecord";
export { clearScheduleAppointmentsPrefetch } from "./services/prefetchScheduleAppointments";
export { prepareScheduleAppointments } from "./services/prepareScheduleAppointments";
export { useAddAppointmentStore } from "./state/addAppointmentStore";
export {
  selectCalendarDay,
  useCalendarSelectionStore,
  useIsCalendarDaySelected,
} from "./state/calendarSelectionStore";
export {
  DEFAULT_APPOINTMENT_DURATION_OPTIONS,
  getDefaultAppointmentDurationMinutes,
  getDefaultLocationId,
  resolveDefaultLocationId,
  useDefaultLocationId,
  useHourFormat,
  useSchedulePreferencesStore,
  useWeekStartsOn,
  type DefaultAppointmentDurationMinutes,
  type DefaultCalendarView,
  type HourFormat,
} from "./state/schedulePreferencesStore";
export {
  applyScheduleViewPreference,
  setScheduleViewMode,
  useScheduleViewModeStore,
  type ScheduleViewMode,
} from "./state/scheduleViewModeStore";
export { combineDateAndTime } from "./utils/combineDateAndTime";
export { buildAppointmentSubjectFromPatient } from "./utils/buildAppointmentSubjectFromPatient";
export {
  addDays,
  parseDayKey,
  toDayKey,
  todayCalendarDate,
  toLocalDate,
  weekStartDayKey,
  type DayKey,
  type WeekdayIndex,
} from "./utils/calendar";
export { dayjsDateTimePattern } from "./utils/dayjsDateTimePattern";
export { dayjsTimePattern } from "./utils/dayjsTimePattern";
export { formatHourLabel } from "./utils/formatHourLabel";
export { formatTimeRange } from "./utils/formatTimeRange";
export { hourFormatLocale } from "./utils/hourFormatLocale";
