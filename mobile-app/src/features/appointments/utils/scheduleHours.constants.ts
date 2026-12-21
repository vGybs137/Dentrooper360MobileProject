import {
  WEEK_VIEW_DEFAULT_END_HOUR,
  WEEK_VIEW_DEFAULT_START_HOUR,
} from "../constants/schedule.constants";
import { normalizeScheduleHourRange } from "./normalizeScheduleHourRange";

export const DEFAULT_SCHEDULE_HOUR_RANGE = normalizeScheduleHourRange(
  WEEK_VIEW_DEFAULT_START_HOUR,
  WEEK_VIEW_DEFAULT_END_HOUR,
);
