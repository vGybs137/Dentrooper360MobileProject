import { buildAppointmentSubjectFromPatient } from "../utils/buildAppointmentSubjectFromPatient";

import { collapseWhitespace } from "./collapseWhitespace";
import type {
  QuickAddMatchSpan,
  QuickAddPatientCandidate,
} from "./quickAdd.types";

/** Patient subject when matched; otherwise the text left after removing matched spans. */
export function deriveQuickAddSubject(
  original: string,
  spans: QuickAddMatchSpan[],
  patient: QuickAddPatientCandidate | null,
): string {
  if (patient) {
    return buildAppointmentSubjectFromPatient(patient);
  }

  // Strip structural matches including type so leftovers stay clean
  // (e.g. "Random Person cleaning at 2pm" → "Random Person").
  const removable = spans.filter(
    (span) =>
      span.kind === "time" ||
      span.kind === "date" ||
      span.kind === "location" ||
      span.kind === "patient" ||
      span.kind === "type",
  );
  const sorted = [...removable].sort((a, b) => b.start - a.start);
  let remaining = original;
  for (const span of sorted) {
    remaining = remaining.slice(0, span.start) + remaining.slice(span.end);
  }

  remaining = collapseWhitespace(
    remaining
      .replace(/\b(?:at|in|on|for|with|see|this|next|today|tomorrow)\b/gi, " ")
      .replace(/[|,/:]+/g, " "),
  );

  if (remaining.length < 2) {
    return collapseWhitespace(original);
  }
  return remaining;
}
