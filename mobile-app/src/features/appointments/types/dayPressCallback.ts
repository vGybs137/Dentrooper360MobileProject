import type { DayKey } from "../utils/calendar";

export type DayPressCallback = (
  dayKey: DayKey,
  alreadySelected: boolean,
) => void;
