import type { ProviderSession } from "@/core/security";
import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import type { WireAuthUser } from "./authWire.types";

/** Provider session issued with a login response, or null when none was issued. */
export function mapProviderSession(
  user: WireAuthUser,
  fallbackCustomerId: string,
): ProviderSession | null {
  const token = user.provider_session_token?.trim();
  const customerId =
    canonicalCustomerId(user.customer_id) ?? canonicalCustomerId(fallbackCustomerId);
  const operatorId = canonicalOperatorId(user.operator_id);
  if (!token || !customerId || !user.id || !operatorId) {
    return null;
  }

  return {
    token,
    providerId: user.id,
    operatorId,
    customerId,
    expiresAt: user.provider_session_expires_at ?? null,
    absoluteExpiresAt: user.provider_session_absolute_expires_at ?? null,
  };
}
