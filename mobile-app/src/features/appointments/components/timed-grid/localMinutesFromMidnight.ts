import { MINUTES_PER_HOUR } from "../../utils/calendar";

export function localMinutesFromMidnight(date: Date): number {
  return date.getHours() * MINUTES_PER_HOUR + date.getMinutes();
}
