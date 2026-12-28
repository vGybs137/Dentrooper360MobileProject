/**
 * Provider logout: revokes only the signed-in provider's session, stops
 * synchronization and keeps the device paired with its credentials.
 */
export async function logout(): Promise<void> {
  const { completeProviderLogout } = await import("../completeProviderLogout");
  await completeProviderLogout();
}
