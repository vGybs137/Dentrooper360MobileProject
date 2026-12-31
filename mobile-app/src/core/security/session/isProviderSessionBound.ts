import { canonicalOperatorId, sameCustomerId } from "@/shared";

import type { ProviderSession } from "../types";

/**
 * True when the clinical session belongs to this clinic registration and, when
 * named, to that provider and operator. Never true across clinics or operators.
 */
export function isProviderSessionBound(
  session: ProviderSession | null,
  binding: {
    customerId: string | null;
    providerId: string | null;
    operatorId?: string | null;
  },
): session is ProviderSession {
  if (!session || !binding.customerId) {
    return false;
  }

  if (!sameCustomerId(session.customerId, binding.customerId)) {
    return false;
  }

  if (binding.providerId !== null && session.providerId !== binding.providerId) {
    return false;
  }

  const sessionOperatorId = canonicalOperatorId(session.operatorId);
  if (!sessionOperatorId) {
    return false;
  }
  if (binding.operatorId === undefined) {
    return true;
  }

  return canonicalOperatorId(binding.operatorId) === sessionOperatorId;
}
