import { documentDirectory } from "expo-file-system/legacy";

import { sanitizeCalendarPerformanceClinicFileId } from "../utils/sanitizeCalendarPerformanceClinicFileId";

export function calendarPerformanceFixtureRegistryUri(clinicId: string): string {
  const root = documentDirectory ?? "";
  return `${root}cal-t-003-fixtures-${sanitizeCalendarPerformanceClinicFileId(clinicId)}.json`;
}
