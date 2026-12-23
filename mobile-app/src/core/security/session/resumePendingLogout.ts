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
