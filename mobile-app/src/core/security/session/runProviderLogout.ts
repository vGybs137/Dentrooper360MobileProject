export type ProviderLogoutSteps = {
  /** Crash marker. While set, the next launch finishes this logout. */
  markPending: () => Promise<void>;
  /** Cancels scheduled and background synchronization. */
  stopSync: () => void;
  /**
   * Optional last push. Logout does not wait for it before sealing clinical
   * access; leftover work stays in the original operator database.
   */
  finalSync?: () => Promise<void>;
  /** Withholds the provider credential from new requests and invalidates retries. */
  begin: () => void;
  waitForSyncIdle: () => Promise<void>;
  /** Server revocation of this provider session only. Best-effort. */
  revoke: () => Promise<void>;
  /** Deletes the stored provider session and provider-scoped runtime state. */
  clearLocal: () => Promise<void>;
  clearMarker: () => Promise<void>;
  end: () => void;
};

/**
 * Provider logout. Device registration, device refresh and recovery credentials
 * are never part of these steps. Clinical access is sealed as soon as logout
 * begins. If local deletion fails, the marker and the in-progress flag stay set
 * so the provider credential remains unusable until the next launch completes
 * the logout.
 */
export async function runProviderLogout(steps: ProviderLogoutSteps): Promise<void> {
  try {
    await steps.markPending();
  } catch {
    // A missing marker weakens crash recovery. The logout still runs.
  }

  steps.stopSync();
  steps.begin();
  try {
    await steps.waitForSyncIdle();
  } catch {
    // A sync that failed is idle.
  }

  await steps.revoke();
  await steps.clearLocal();
  try {
    await steps.clearMarker();
  } catch {
    // The next launch repeats the local deletion while the marker remains.
  }
  steps.end();
}
