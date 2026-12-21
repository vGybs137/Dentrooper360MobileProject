import { clearSessionWithinLock } from "./clearSessionWithinLock";
import { withSessionWriteLock } from "./sessionLock";

export async function clearSession(options?: {
  capturedCustomerId?: string | null;
}): Promise<void> {
  await withSessionWriteLock(() => clearSessionWithinLock(options));
}
