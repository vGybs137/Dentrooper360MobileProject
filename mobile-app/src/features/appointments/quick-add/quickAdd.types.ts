import type { DayKey } from "../utils/calendar";

export type QuickAddPatientCandidate = {
  id: string;
  displayName: string;
  phoneNumber: string | null;
};

export type QuickAddNamedCandidate = {
  id: string;
  names: string[];
};

export type QuickAddMatchSpan = {
  kind: "patient" | "type" | "location" | "time" | "date";
  start: number;
  end: number;
};

export type ParsedQuickAdd = {
  subject: string;
  patientId: string | null;
  typeId: string | null;
  locationId: string | null;
  /** When set, overrides the selected calendar day. */
  preferredDayKey: DayKey | null;
  preferredStartMinutes: number | null;
  matchedSpans: QuickAddMatchSpan[];
  confidence: {
    patient: number;
    type: number;
    location: number;
    time: number;
    date: number;
  };
};

export type ParseQuickAddAppointmentArgs = {
  text: string;
  patients: QuickAddPatientCandidate[];
  types: QuickAddNamedCandidate[];
  locations: QuickAddNamedCandidate[];
  /** Inclusive working-hour window used to disambiguate bare hours. */
  startHour: number;
  endHour: number;
  /** Anchor for relative dates like "this Friday" (defaults to today). */
  referenceDayKey?: DayKey;
};

/** A matched text range with the extractor's confidence in it. */
export type QuickAddSpanHit = {
  start: number;
  end: number;
  confidence: number;
};
