import { collapseWhitespace } from "./collapseWhitespace";
import { deriveQuickAddSubject } from "./deriveQuickAddSubject";
import { extractAppointmentDate } from "./extractAppointmentDate";
import { extractAppointmentTime } from "./extractAppointmentTime";
import { matchAppointmentLocation } from "./matchAppointmentLocation";
import { matchAppointmentPatient } from "./matchAppointmentPatient";
import { matchAppointmentType } from "./matchAppointmentType";
import { normalizeQuickAddText } from "./normalizeQuickAddText";
import type {
  ParsedQuickAdd,
  ParseQuickAddAppointmentArgs,
  QuickAddMatchSpan,
  QuickAddSpanHit,
} from "./quickAdd.types";

/**
 * Deterministic freeform quick-add parser (date → time → location → patient → type → subject).
 * Each stage skips text already claimed by an earlier stage.
 */
export function parseQuickAddAppointment({
  text,
  patients,
  types,
  locations,
  startHour,
  endHour,
  referenceDayKey,
}: ParseQuickAddAppointmentArgs): ParsedQuickAdd {
  const original = collapseWhitespace(text);
  const textNorm = normalizeQuickAddText(original);
  const matchedSpans: QuickAddMatchSpan[] = [];
  const confidence = { patient: 0, type: 0, location: 0, time: 0, date: 0 };
  const record = (kind: QuickAddMatchSpan["kind"], hit: QuickAddSpanHit) => {
    confidence[kind] = hit.confidence;
    matchedSpans.push({ kind, start: hit.start, end: hit.end });
  };

  const dateHit = extractAppointmentDate(original, referenceDayKey);
  if (dateHit) record("date", dateHit);

  const timeHit = extractAppointmentTime(original, startHour, endHour);
  if (timeHit) record("time", timeHit);

  const locationHit = matchAppointmentLocation(original, textNorm, locations, matchedSpans);
  if (locationHit) record("location", locationHit.hit);

  const patientHit = matchAppointmentPatient(original, textNorm, patients, matchedSpans);
  if (patientHit) record("patient", patientHit.hit);

  const typeHit = matchAppointmentType(original, textNorm, types, matchedSpans);
  if (typeHit) record("type", typeHit.hit);

  const matchedPatient = patientHit?.patient ?? null;
  return {
    subject: deriveQuickAddSubject(original, matchedSpans, matchedPatient),
    patientId: matchedPatient?.id ?? null,
    typeId: typeHit?.id ?? null,
    locationId: locationHit?.id ?? null,
    preferredDayKey: dateHit?.value ?? null,
    preferredStartMinutes: timeHit?.value ?? null,
    matchedSpans,
    confidence,
  };
}
