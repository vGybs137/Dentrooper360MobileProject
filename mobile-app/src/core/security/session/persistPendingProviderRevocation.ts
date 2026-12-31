import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import type { ProviderSession } from "../types";
import { readPendingProviderRevocations } from "../vault/readPendingProviderRevocations";
import { writePendingProviderRevocations } from "../vault/writePendingProviderRevocations";

/**
 * Records a provider-session revocation that still has to reach the server.
 * The stored token cannot be used as a live session.
 */
export async function persistPendingProviderRevocation(
  session: Pick<ProviderSession, "token" | "providerId" | "customerId" | "operatorId">,
): Promise<void> {
  const customerId = canonicalCustomerId(session.customerId);
  const providerId = session.providerId.trim();
  const operatorId = canonicalOperatorId(session.operatorId);
  const token = session.token.trim();
  if (!customerId || !providerId || !operatorId || !token) {
    return;
  }

  const existing = await readPendingProviderRevocations();
  const next = existing.filter(
    (item) =>
      !(
        canonicalCustomerId(item.customerId) === customerId &&
        canonicalOperatorId(item.operatorId) === operatorId
      ),
  );
  next.push({ customerId, providerId, operatorId, token });
  await writePendingProviderRevocations(next);
}
