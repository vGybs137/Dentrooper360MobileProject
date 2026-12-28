import { isRecoverableRefreshFailure } from "./isRecoverableRefreshFailure";

/**
 * Runs a device refresh. Only an expired (not revoked) device session falls back
 * to registration recovery. When no recovery credential exists, the original
 * refresh error is rethrown unchanged.
 */
export async function runRefreshWithRecovery<T>(steps: {
  refresh: () => Promise<T>;
  recover: () => Promise<T | null>;
}): Promise<T> {
  try {
    return await steps.refresh();
  } catch (error) {
    if (!isRecoverableRefreshFailure(error)) {
      throw error;
    }

    const recovered = await steps.recover();
    if (recovered === null) {
      throw error;
    }
    return recovered;
  }
}
