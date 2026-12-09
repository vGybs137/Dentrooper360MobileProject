export class CredentialWriteRejectedError extends Error {
  readonly refreshToken: string | null;

  constructor(refreshToken: string | null) {
    super("Credential write rejected because logout is in progress.");
    this.name = "CredentialWriteRejectedError";
    this.refreshToken = refreshToken;
  }
}

export function canCommitCredentialWrite(
  state: { logoutInProgress: boolean; sessionEpoch: number },
  capturedEpoch: number,
): boolean {
  return !state.logoutInProgress && state.sessionEpoch === capturedEpoch;
}

/**
 * Stores a credential only when this operation still belongs to the current
 * session generation. A rejected refresh token is revoked so rotation cannot
 * leave a live token that logout never saw.
 */
export async function commitCredentialWrite<T>(input: {
  logoutInProgress: boolean;
  sessionEpoch: number;
  capturedEpoch: number;
  refreshToken: string | null;
  revoke: (token: string) => Promise<void>;
  commit: () => Promise<T>;
}): Promise<T> {
  if (
    !canCommitCredentialWrite(
      {
        logoutInProgress: input.logoutInProgress,
        sessionEpoch: input.sessionEpoch,
      },
      input.capturedEpoch,
    )
  ) {
    if (input.refreshToken) {
      await input.revoke(input.refreshToken);
    }
    throw new CredentialWriteRejectedError(input.refreshToken);
  }

  try {
    return await input.commit();
  } catch (error) {
    if (error instanceof CredentialWriteRejectedError && error.refreshToken) {
      await input.revoke(error.refreshToken);
    }
    throw error;
  }
}

export type DeviceCredentialSnapshot = {
  customerIds: string[];
  clinicTokens: Record<string, string | null>;
  activeToken: string | null;
  storedActiveToken: string | null;
};

export function collectRefreshTokens(
  snapshot: DeviceCredentialSnapshot,
): string[] {
  const tokens = new Set<string>();
  const add = (value: string | null | undefined) => {
    const trimmed = value?.trim();
    if (trimmed) {
      tokens.add(trimmed);
    }
  };

  add(snapshot.activeToken);
  add(snapshot.storedActiveToken);
  for (const customerId of snapshot.customerIds) {
    add(snapshot.clinicTokens[customerId]);
  }

  return [...tokens];
}

/**
 * Revokes every stored device refresh token, then deletes the vault copies
 * and the active session. A failed revoke does not keep the local copy.
 */
export async function wipeDeviceCredentials(deps: {
  loadSnapshot: () => Promise<DeviceCredentialSnapshot>;
  revoke: (token: string) => Promise<void>;
  clearClinicToken: (customerId: string) => Promise<void>;
  clearActiveSession: () => Promise<void>;
}): Promise<void> {
  const snapshot = await deps.loadSnapshot();
  const tokens = collectRefreshTokens(snapshot);

  for (const token of tokens) {
    try {
      await deps.revoke(token);
    } catch {
      // Server logout is best-effort. The local copy is still deleted.
    }
  }

  for (const customerId of snapshot.customerIds) {
    await deps.clearClinicToken(customerId);
  }

  await deps.clearActiveSession();
}

/**
 * Returns true when session restore must not run.
 * A pending marker means a previous logout died before the vault was empty.
 */
export async function resumePendingLogout(input: {
  pending: boolean;
  logoutInProgress: boolean;
  begin: () => void;
  end: () => void;
  wipe: () => Promise<void>;
  clearMarker: () => Promise<void>;
}): Promise<boolean> {
  if (input.logoutInProgress) {
    return true;
  }

  if (!input.pending) {
    return false;
  }

  input.begin();
  await input.wipe();
  await input.clearMarker();
  input.end();
  return true;
}
