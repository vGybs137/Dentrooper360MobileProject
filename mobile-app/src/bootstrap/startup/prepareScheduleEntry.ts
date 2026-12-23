import { prepareScheduleAppointments } from "@/features/appointments";

/** Warms the active clinic's schedule before the schedule tab renders. */
export async function prepareScheduleEntry(): Promise<void> {
  await prepareScheduleAppointments();
}
