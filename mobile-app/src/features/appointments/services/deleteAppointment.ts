import type { Database } from "@nozbe/watermelondb";

import { requestSync } from "@/core/sync";

import type { AppointmentDetails } from "../hooks/useAppointmentDetails";

/** Soft-deletes the appointment for sync, then requests a sync pass. */
export async function deleteAppointment(
  database: Database,
  appointment: AppointmentDetails["appointment"],
): Promise<void> {
  await database.write(async () => {
    await appointment.markAsDeleted();
  });
  requestSync();
}
