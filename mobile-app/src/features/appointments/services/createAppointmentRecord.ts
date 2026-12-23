import type { Database } from "@nozbe/watermelondb";

import {
  applyNewAppointmentFields,
  type NewAppointmentFields,
} from "./createAppointment";

type AppointmentRecord = Parameters<typeof applyNewAppointmentFields>[0];

/**
 * Creates a new appointment record. It does not open a writer: callers run it
 * inside their own `database.write` block so it commits atomically with their
 * other writes.
 */
export function createAppointmentRecord(
  database: Database,
  fields: NewAppointmentFields,
): Promise<AppointmentRecord> {
  return database.get<AppointmentRecord>("appointments").create((record) => {
    applyNewAppointmentFields(record, fields);
  });
}
