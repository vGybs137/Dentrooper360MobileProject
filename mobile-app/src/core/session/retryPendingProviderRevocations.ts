import {
  clearPendingProviderRevocation,
  readPendingProviderRevocations,
  revokeProviderSessionBestEffort,
} from "@/core/security";

/**
 * Retries durable provider-session revocations after an offline logout.
 * Success and a terminal 401 drop the record. Network failures keep it.
 */
export async function retryPendingProviderRevocations(): Promise<void> {
  const pending = await readPendingProviderRevocations();
  for (const record of pending) {
    const revoked = await revokeProviderSessionBestEffort(record.token);
    if (revoked) {
      await clearPendingProviderRevocation({
        customerId: record.customerId,
        providerId: record.providerId,
        operatorId: record.operatorId,
      });
    }
  }
}
