export type ScopedRefreshSteps = {
  readScopeKey: () => string;
  readAccessToken: () => string | null;
  hasMemoryRefreshToken: () => boolean;
  recycle: () => Promise<unknown>;
  restore: () => Promise<unknown>;
};

/**
 * Device refresh for a request that failed with an expired device session.
 * A request from an earlier clinic, provider session or session generation is
 * never refreshed or retried. When another request already replaced the access
 * token, the retry uses it without rotating the refresh token again.
 */
export async function runScopedRefresh(
  steps: ScopedRefreshSteps,
  scopeKey: string,
  sentAccessToken: string | null,
): Promise<boolean> {
  if (steps.readScopeKey() !== scopeKey) {
    return false;
  }

  const current = steps.readAccessToken();
  if (!current || current === sentAccessToken) {
    if (steps.hasMemoryRefreshToken()) {
      await steps.recycle();
    } else if (!(await steps.restore())) {
      return false;
    }
  }

  return steps.readScopeKey() === scopeKey;
}
