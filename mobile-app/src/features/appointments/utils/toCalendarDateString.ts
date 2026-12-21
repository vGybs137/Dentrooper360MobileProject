import dayjs from "dayjs";

export function toCalendarDateString(date: Date): string {
  return dayjs(date).format("YYYY-MM-DD");
}
