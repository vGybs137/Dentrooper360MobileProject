import type { CalendarPerformanceFixtureAppointment } from "./calendarPerformance.types";

export type LocalOnlyCalendarPerformanceRaw = {
  id: string;
  _status: "synced";
  _changed: "";
  provider_id: string;
  patient_id: null;
  type_id: null;
  location_id: string;
  subject: string;
  status: "New";
  description: string;
  start_time: number;
  end_time: number;
};

/**
 * Build a local-only Watermelon raw row.
 * `_status: synced` keeps the row out of the push change set.
 */
export function buildLocalOnlyCalendarPerformanceRaw(input: {
  id: string;
  providerId: string;
  locationId: string;
  fixture: CalendarPerformanceFixtureAppointment;
}): LocalOnlyCalendarPerformanceRaw {
  return {
    id: input.id,
    _status: "synced",
    _changed: "",
    provider_id: input.providerId,
    patient_id: null,
    type_id: null,
    location_id: input.locationId,
    subject: input.fixture.subject,
    status: "New",
    description: `Synthetic CAL-T-003 fixture ${input.fixture.fixtureKey}. Do not use in production.`,
    start_time: input.fixture.startTime.getTime(),
    end_time: input.fixture.endTime.getTime(),
  };
}
