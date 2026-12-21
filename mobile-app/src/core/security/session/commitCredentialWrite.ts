import { canCommitCredentialWrite } from "./canCommitCredentialWrite";
import { CredentialWriteRejectedError } from "./CredentialWriteRejectedError";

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
