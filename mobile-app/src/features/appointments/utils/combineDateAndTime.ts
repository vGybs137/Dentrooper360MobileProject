import dayjs from "dayjs";

export function combineDateAndTime(date: Date, time: Date): Date {
  return dayjs(date)
    .startOf("day")
    .hour(dayjs(time).hour())
    .minute(dayjs(time).minute())
    .second(0)
    .millisecond(0)
    .toDate();
}
