import { findNormalizedPhrase } from "./findNormalizedPhrase";
import { normalizeQuickAddText } from "./normalizeQuickAddText";
import { overlapsMatchedSpan } from "./overlapsMatchedSpan";
import type {
  QuickAddMatchSpan,
  QuickAddPatientCandidate,
  QuickAddSpanHit,
} from "./quickAdd.types";

type PatientHit = {
  patient: QuickAddPatientCandidate;
  hit: QuickAddSpanHit;
  nameLen: number;
};

type PatientMatchInput = {
  text: string;
  textNorm: string;
  used: QuickAddMatchSpan[];
};

/** Short middle-name particles that may be omitted in casual typing. */
const SKIPPABLE_NAME_PARTICLES = new Set([
  "al",
  "el",
  "de",
  "da",
  "di",
  "du",
  "van",
  "von",
  "bin",
  "ibn",
]);

/** Longer display names win; equal lengths prefer higher confidence. */
function isPreferredHit(candidate: PatientHit, best: PatientHit | null): boolean {
  return (
    !best ||
    candidate.nameLen > best.nameLen ||
    (candidate.nameLen === best.nameLen &&
      candidate.hit.confidence > best.hit.confidence)
  );
}

function exactNameHit(
  patient: QuickAddPatientCandidate,
  { text, textNorm, used }: PatientMatchInput,
): PatientHit | null {
  const nameNorm = normalizeQuickAddText(patient.displayName);
  if (!nameNorm || nameNorm.length < 2) return null;

  const found = findNormalizedPhrase(textNorm, text, nameNorm);
  if (!found) return null;
  if (overlapsMatchedSpan(found.start, found.end, used)) return null;

  const exact = textNorm === nameNorm;
  const tokenCount = nameNorm.split(" ").length;
  const confidence = exact ? 1 : tokenCount >= 2 ? 0.85 : 0.7;
  if (confidence < 0.85 && !exact) return null;

  return {
    patient,
    hit: { ...found, confidence },
    nameLen: patient.displayName.length,
  };
}

/** Normalized range from the first to the last token when all appear in order. */
function orderedTokenRange(
  tokens: string[],
  textNorm: string,
): { start: number; end: number } | null {
  let cursor = 0;
  let start = -1;
  let end = -1;
  for (const token of tokens) {
    const index = textNorm.indexOf(token, cursor);
    if (index < 0) return null;
    if (start < 0) start = index;
    end = index + token.length;
    cursor = end;
  }
  if (start < 0 || end < 0) return null;
  return { start, end };
}

/** Light fuzzy fallback: significant name tokens appear in order. */
function fuzzyNameHit(
  patient: QuickAddPatientCandidate,
  { text, textNorm, used }: PatientMatchInput,
): PatientHit | null {
  const allTokens = normalizeQuickAddText(patient.displayName)
    .split(" ")
    .filter((token) => token.length > 0);
  const requiredTokens = allTokens.filter(
    (token) => !SKIPPABLE_NAME_PARTICLES.has(token),
  );
  if (requiredTokens.length < 2) return null;

  const range = orderedTokenRange(requiredTokens, textNorm);
  if (!range) return null;

  // Prefer contiguous phrase; otherwise span from first→last required token.
  const found =
    findNormalizedPhrase(textNorm, text, requiredTokens.join(" ")) ??
    findNormalizedPhrase(textNorm, text, textNorm.slice(range.start, range.end));
  if (!found) return null;
  if (overlapsMatchedSpan(found.start, found.end, used)) return null;

  const skippedParticle = requiredTokens.length < allTokens.length;
  return {
    patient,
    hit: { ...found, confidence: skippedParticle ? 0.7 : 0.65 },
    nameLen: patient.displayName.length,
  };
}

function bestPatientHit(
  patients: QuickAddPatientCandidate[],
  input: PatientMatchInput,
  toHit: (patient: QuickAddPatientCandidate, input: PatientMatchInput) => PatientHit | null,
): PatientHit | null {
  let best: PatientHit | null = null;
  for (const patient of patients) {
    const candidate = toHit(patient, input);
    if (candidate && isPreferredHit(candidate, best)) best = candidate;
  }
  return best;
}

/** Exact full-name match first; fuzzy in-order token match only when none is found. */
export function matchAppointmentPatient(
  text: string,
  textNorm: string,
  patients: QuickAddPatientCandidate[],
  used: QuickAddMatchSpan[],
): { patient: QuickAddPatientCandidate; hit: QuickAddSpanHit } | null {
  const input = { text, textNorm, used };
  const best =
    bestPatientHit(patients, input, exactNameHit) ??
    bestPatientHit(patients, input, fuzzyNameHit);
  return best ? { patient: best.patient, hit: best.hit } : null;
}
