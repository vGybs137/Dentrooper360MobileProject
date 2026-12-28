import { sameCustomerId } from "@/shared";

import type { ProviderSession } from "../types";

/**
 * True when the provider session belongs to this clinic registration and, when
 * a provider is named, to that provider. Never true across clinics or providers.
 */
export function isProviderSessionBound(
  session: ProviderSession | null,
  binding: { customerId: string | null; providerId: string | null },
): session is ProviderSession {
  if (!session || !binding.customerId) {
    return false;
  }

  if (!sameCustomerId(session.customerId, binding.customerId)) {
    return false;
  }

  return binding.providerId === null || session.providerId === binding.providerId;
}
