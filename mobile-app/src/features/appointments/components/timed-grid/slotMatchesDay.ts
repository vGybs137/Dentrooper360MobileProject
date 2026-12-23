import { toDayKey, type DayKey } from "../../utils/calendar";

export function slotMatchesDay(start: Date, dayKey: DayKey): boolean {
  return toDayKey(start) === dayKey;
}
