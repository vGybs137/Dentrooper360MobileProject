import { canonicalCustomerId, sameCustomerId } from "@/shared";

import type { LocationByCustomer } from "./scopeDefaultLocation.types";

export function readScopedDefaultLocationId(
  byCustomer: LocationByCustomer,
  customerId: string | null | undefined,
): string | null {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return null;
  }

  if (id in byCustomer) {
    return byCustomer[id] ?? null;
  }

  for (const [key, locationId] of Object.entries(byCustomer)) {
    if (sameCustomerId(key, id)) {
      return locationId;
    }
  }

  return null;
}
