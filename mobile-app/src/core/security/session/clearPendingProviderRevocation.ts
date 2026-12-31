import { canonicalCustomerId, canonicalOperatorId, sameCustomerId } from "@/shared";

import { readPendingProviderRevocations } from "../vault/readPendingProviderRevocations";
import { writePendingProviderRevocations } from "../vault/writePendingProviderRevocations";

export async function clearPendingProviderRevocation(input: {
  customerId: string;
  providerId?: string | null;
  operatorId?: string | null;
}): Promise<void> {
  const customerId = canonicalCustomerId(input.customerId);
  if (!customerId) {
    return;
  }

  const operatorId = canonicalOperatorId(input.operatorId);
  const existing = await readPendingProviderRevocations();
  const next = existing.filter((item) => {
    if (!sameCustomerId(item.customerId, customerId)) {
      return true;
    }
    if (operatorId && canonicalOperatorId(item.operatorId) !== operatorId) {
      return true;
    }
    if (input.providerId && item.providerId !== input.providerId) {
      return true;
    }
    return false;
  });
  await writePendingProviderRevocations(next);
}
