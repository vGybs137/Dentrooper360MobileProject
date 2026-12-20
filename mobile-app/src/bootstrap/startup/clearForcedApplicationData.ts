/**
 * Runs the support wipe when FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH is set.
 * Resolves true when local data was wiped; the caller then routes to onboarding.
 */
export async function clearForcedApplicationData(): Promise<boolean> {
  const { FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH, clearApplicationData } =
    await import("./clearApplicationData");

  if (!FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH) {
    return false;
  }

  console.warn("[wipe] Clearing all local application data…");
  await clearApplicationData();
  return true;
}
