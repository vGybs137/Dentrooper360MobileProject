import type { Database } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { clinicHasForeignCalendarPerformanceAppointments } from "../utils/clinicHasForeignCalendarPerformanceAppointments";

import { readCalendarPerformanceFixtureRegistry } from "./readCalendarPerformanceFixtureRegistry";

/**
 * Measurement fixtures may be written only into a clinic whose appointments
 * are empty or already tracked CAL-T-003 identities.
 */
export async function assertCalendarPerformanceClinicIsolation(
  database: Database,
  clinicId: string,
): Promise<string[]> {
  const registry = await readCalendarPerformanceFixtureRegistry(clinicId);
  const appointmentIds = await database
    .get<Appointment>("appointments")
    .query()
    .fetchIds();

  if (
    clinicHasForeignCalendarPerformanceAppointments(
      appointmentIds,
      registry.ids,
    )
  ) {
    throw new Error(
      "Calendar performance fixtures require an isolated clinic with no untracked appointments.",
    );
  }

  return registry.ids;
}
