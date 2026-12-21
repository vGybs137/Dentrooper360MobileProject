import dayjs from "dayjs";

/** Next whole hour from now — shared default for new appointment slots. */
export function defaultAppointmentStart(): Date {
  return dayjs().add(1, "hour").startOf("hour").toDate();
}
