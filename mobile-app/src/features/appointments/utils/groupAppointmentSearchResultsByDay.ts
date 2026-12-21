import type { MonthDayEventPreview } from "../types";
import { toDayKey, type DayKey } from "./calendar";

export type AppointmentSearchResultsDayGroup = {
  dayKey: DayKey;
  events: MonthDayEventPreview[];
};

export function groupAppointmentSearchResultsByDay(
  results: MonthDayEventPreview[],
): AppointmentSearchResultsDayGroup[] {
  const groups: AppointmentSearchResultsDayGroup[] = [];
  const indexByDayKey = new Map<DayKey, number>();

  for (const event of results) {
    const dayKey = toDayKey(new Date(event.startTime));
    const existingIndex = indexByDayKey.get(dayKey);

    if (existingIndex === undefined) {
      indexByDayKey.set(dayKey, groups.length);
      groups.push({ dayKey, events: [event] });
      continue;
    }

    groups[existingIndex].events.push(event);
  }

  return groups;
}
