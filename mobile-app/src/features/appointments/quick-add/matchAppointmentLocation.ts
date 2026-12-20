import { findNormalizedPhrase } from "./findNormalizedPhrase";
import { normalizeQuickAddText } from "./normalizeQuickAddText";
import { overlapsMatchedSpan } from "./overlapsMatchedSpan";
import type {
  QuickAddMatchSpan,
  QuickAddNamedCandidate,
  QuickAddSpanHit,
} from "./quickAdd.types";

function scoreLocationHit(
  text: string,
  textNorm: string,
  name: string,
): QuickAddSpanHit | null {
  const nameNorm = normalizeQuickAddText(name);
  if (nameNorm.length < 3) return null;

  const found = findNormalizedPhrase(textNorm, text, nameNorm);
  if (!found) return null;

  const before = text.slice(0, found.start).trimEnd();
  const atEnd = found.end >= text.trimEnd().length;
  const afterSeparator = /(?:,|\bat\b|\bin\b)\s*$/i.test(before);

  let confidence = 0.6;
  if (normalizeQuickAddText(text) === nameNorm) confidence = 1;
  else if (atEnd || afterSeparator) confidence = 0.8;

  if (confidence < 0.6) return null;
  return { ...found, confidence };
}

/** Best location name not overlapping earlier matches; ties prefer the longer name. */
export function matchAppointmentLocation(
  text: string,
  textNorm: string,
  locations: QuickAddNamedCandidate[],
  used: QuickAddMatchSpan[],
): { id: string; hit: QuickAddSpanHit } | null {
  let best: { id: string; hit: QuickAddSpanHit; nameLen: number } | null = null;

  for (const location of locations) {
    for (const name of location.names) {
      const hit = scoreLocationHit(text, textNorm, name);
      if (!hit) continue;
      if (overlapsMatchedSpan(hit.start, hit.end, used)) continue;
      if (
        !best ||
        hit.confidence > best.hit.confidence ||
        (hit.confidence === best.hit.confidence &&
          name.length > best.nameLen)
      ) {
        best = { id: location.id, hit, nameLen: name.length };
      }
    }
  }

  return best ? { id: best.id, hit: best.hit } : null;
}
