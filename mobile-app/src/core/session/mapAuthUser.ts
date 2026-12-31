import type { AuthUser } from "@/core/security";
import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import type { WireAuthUser } from "./authWire.types";

export function mapAuthUser(user: WireAuthUser): AuthUser {
  const operatorId = canonicalOperatorId(user.operator_id);
  if (!operatorId) {
    throw new Error("Operator identity is missing or malformed.");
  }

  return {
    id: user.id,
    operatorId,
    customerId: canonicalCustomerId(user.customer_id),
    fullName: user.full_name,
    email: user.email ?? null,
    currencySymbol: user.currency_symbol ?? null,
    color: user.color,
    syncScope: user.sync_scope ?? null,
    scopeVersion: user.scope_version ?? null,
    roleName: user.role_name ?? null,
  };
}
