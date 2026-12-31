import { canonicalOperatorId, sameCustomerId } from "@/shared";

import type { ProviderSession } from "../types";

/**
 * True when the clinical session belongs to this clinic, provider and operator.
 * Session discovery may read a stored record first; clinical authorization
 * always requires an explicit matching operator identity.
 */
export function isProviderSessionBound(
  session: ProviderSession | null,
  binding: {
    customerId: string | null;
    providerId: string | null;
    operatorId: string | null;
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
  const boundOperatorId = canonicalOperatorId(binding.operatorId);
  if (!sessionOperatorId || !boundOperatorId) {
    return false;
  }

  return boundOperatorId === sessionOperatorId;
}
