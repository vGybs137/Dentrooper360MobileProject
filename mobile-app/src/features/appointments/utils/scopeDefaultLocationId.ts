import { canonicalCustomerId } from "@/shared";

import type {
  LocationByCustomer,
  ScopedDefaultLocation,
} from "./scopeDefaultLocation.types";

function normalizeLocationMap(value: unknown): LocationByCustomer {
  if (!value || typeof value !== "object" || Array.isArray(value)) {
    return {};
  }

  const map: LocationByCustomer = {};
  for (const [key, locationId] of Object.entries(value)) {
    const id = canonicalCustomerId(key);
    if (!id) {
      continue;
    }
    if (locationId === null || typeof locationId === "string") {
      map[id] = locationId;
    }
  }
  return map;
}

/**
 * Turns the old single defaultLocationId into a per-clinic map.
 * `activeCustomerId === undefined` means the signed-in clinic is not known yet,
 * so the legacy string is kept. `null` means there is no clinic, so it is dropped.
 */
export function scopeDefaultLocationId(input: {
  storedLocationId?: string | null;
  storedByCustomer?: unknown;
  activeCustomerId?: string | null;
}): ScopedDefaultLocation {
  const byCustomer = normalizeLocationMap(input.storedByCustomer);
  const legacy =
    typeof input.storedLocationId === "string" && input.storedLocationId.trim()
      ? input.storedLocationId
      : null;

  if (!legacy) {
    return { byCustomer, legacyLocationId: null };
  }

  if (input.activeCustomerId === undefined) {
    return { byCustomer, legacyLocationId: legacy };
  }

  const id = canonicalCustomerId(input.activeCustomerId);
  if (!id) {
    return { byCustomer, legacyLocationId: null };
  }

  if (!(id in byCustomer)) {
    byCustomer[id] = legacy;
  }

  return { byCustomer, legacyLocationId: null };
}
