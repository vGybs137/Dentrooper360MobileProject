export class CredentialWriteRejectedError extends Error {
  readonly refreshToken: string | null;

  constructor(refreshToken: string | null) {
    super("Credential write rejected because logout is in progress.");
    this.name = "CredentialWriteRejectedError";
    this.refreshToken = refreshToken;
  }
}
