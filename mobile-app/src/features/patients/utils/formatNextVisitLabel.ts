import dayjs from "dayjs";

import { patientScheduleBinding } from "../services/patientScheduleBinding";

type HourFormat = "12h" | "24h";

/** Compact label for patient cards, e.g. "23 Aug, 2:00 PM". */
export function formatNextVisitLabel(
  date: Date | null | undefined,
  hourFormat?: HourFormat,
): string | null {
  if (!date || Number.isNaN(date.getTime())) {
    return null;
  }

  return dayjs(date).format(
    patientScheduleBinding.require().dayjsDateTimePattern(hourFormat),
  );
}
