export function canCommitCredentialWrite(
  state: { logoutInProgress: boolean; sessionEpoch: number },
  capturedEpoch: number,
): boolean {
  return !state.logoutInProgress && state.sessionEpoch === capturedEpoch;
}
