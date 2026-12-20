import { prepareScheduleAppointments } from "@/helpers/schedule/prefetchScheduleAppointments";

/** Warms the active clinic's schedule before the schedule tab renders. */
export async function prepareScheduleEntry(): Promise<void> {
  await prepareScheduleAppointments();
}
