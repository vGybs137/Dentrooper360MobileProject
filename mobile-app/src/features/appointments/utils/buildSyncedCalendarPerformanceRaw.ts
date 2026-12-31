import type { Appointment } from "@/core/database";

export type SyncedCalendarPerformanceRaw = {
  id: string;
  _status: "synced";
  _changed: "";
  provider_id: string;
  patient_id: string | null;
  type_id: string | null;
  location_id: string | null;
  subject: string;
  status: string;
  description: string | null;
  start_time: number;
  end_time: number;
};

function rawString(value: unknown): string {
  return typeof value === "string" ? value : "";
}

function rawOptionalString(value: unknown): string | null {
  return typeof value === "string" ? value : null;
}

function rawNumber(value: unknown): number {
  return typeof value === "number" ? value : 0;
}

/** Copy the current fixture fields and restore local-only `_status: synced`. */
export function buildSyncedCalendarPerformanceRaw(
  appointment: Appointment,
): SyncedCalendarPerformanceRaw {
  const raw = appointment._raw as typeof appointment._raw &
    Record<string, unknown>;
  return {
    id: appointment.id,
    _status: "synced",
    _changed: "",
    provider_id: rawString(raw.provider_id),
    patient_id: rawOptionalString(raw.patient_id),
    type_id: rawOptionalString(raw.type_id),
    location_id: rawOptionalString(raw.location_id),
    subject: rawString(raw.subject),
    status: rawString(raw.status),
    description: rawOptionalString(raw.description),
    start_time: rawNumber(raw.start_time),
    end_time: rawNumber(raw.end_time),
  };
}
