import { findNormalizedPhrase } from "./findNormalizedPhrase";
import { isWholePhraseBoundary } from "./isWholePhraseBoundary";
import { normalizeQuickAddText } from "./normalizeQuickAddText";
import { overlapsMatchedSpan } from "./overlapsMatchedSpan";
import type {
  QuickAddMatchSpan,
  QuickAddNamedCandidate,
  QuickAddSpanHit,
} from "./quickAdd.types";

type TypeHit = {
  id: string;
  hit: QuickAddSpanHit;
  nameLen: number;
  generic: boolean;
};

type TypeMatchInput = {
  text: string;
  textNorm: string;
  used: QuickAddMatchSpan[];
};

/** Boilerplate type names that often appear as prose, not the clinical type. */
const GENERIC_TYPE_NAMES = new Set([
  "appointment",
  "visit",
  "checkup",
  "check up",
  "new",
  "other",
  "general",
]);

function findWholePhrase(
  phraseNorm: string,
  { text, textNorm, used }: TypeMatchInput,
): { start: number; end: number } | null {
  const found = findNormalizedPhrase(textNorm, text, phraseNorm);
  if (!found) return null;
  if (overlapsMatchedSpan(found.start, found.end, used)) return null;
  if (!isWholePhraseBoundary(text, found.start, found.end)) return null;
  return found;
}

/** Whole-phrase match on the full name, else its first word (>= 3 chars) as an alias. */
function typeNameHit(
  id: string,
  name: string,
  input: TypeMatchInput,
): TypeHit | null {
  const nameNorm = normalizeQuickAddText(name);
  if (!nameNorm) return null;

  const found = findWholePhrase(nameNorm, input);
  if (found) {
    return {
      id,
      hit: { ...found, confidence: 1 },
      nameLen: nameNorm.length,
      generic: GENERIC_TYPE_NAMES.has(nameNorm),
    };
  }

  if (nameNorm.length < 3) return null;
  const alias = nameNorm.split(" ")[0] ?? nameNorm;
  if (alias.length < 3) return null;
  const aliasFound = findWholePhrase(alias, input);
  if (!aliasFound) return null;
  return {
    id,
    hit: { ...aliasFound, confidence: 0.8 },
    nameLen: alias.length,
    generic: GENERIC_TYPE_NAMES.has(alias),
  };
}

function bestHitPerType(hits: TypeHit[]): TypeHit[] {
  const bestByType = new Map<string, TypeHit>();
  for (const hit of hits) {
    const prev = bestByType.get(hit.id);
    if (
      !prev ||
      hit.hit.confidence > prev.hit.confidence ||
      (hit.hit.confidence === prev.hit.confidence &&
        hit.nameLen > prev.nameLen)
    ) {
      bestByType.set(hit.id, hit);
    }
  }
  return [...bestByType.values()];
}

/** Prefers clinical over generic type names, then the latest mention in the text. */
export function matchAppointmentType(
  text: string,
  textNorm: string,
  types: QuickAddNamedCandidate[],
  used: QuickAddMatchSpan[],
): { id: string; hit: QuickAddSpanHit } | null {
  const input = { text, textNorm, used };
  const hits = types.flatMap((type) =>
    type.names
      .map((name) => typeNameHit(type.id, name, input))
      .filter((hit): hit is TypeHit => hit !== null),
  );

  const accepted = hits.filter((hit) => hit.hit.confidence >= 0.8);
  if (accepted.length === 0) return null;

  const unique = bestHitPerType(accepted);
  const preferred = unique.filter((hit) => !hit.generic);
  const pool = preferred.length > 0 ? preferred : unique;

  // Clinical type often comes after boilerplate like "New appointment".
  pool.sort(
    (a, b) =>
      b.hit.start - a.hit.start ||
      b.hit.confidence - a.hit.confidence ||
      b.nameLen - a.nameLen,
  );
  const top = pool[0];
  return top ? { id: top.id, hit: top.hit } : null;
}
