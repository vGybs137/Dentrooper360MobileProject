import { FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH } from "./forceClearOnLaunch.constants";

/**
 * Runs the support wipe when FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH is set.
 * Resolves true when local data was wiped; the caller then routes to onboarding.
 */
export async function clearForcedApplicationData(): Promise<boolean> {
  if (!FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH) {
    return false;
  }

  const { clearApplicationData } = await import("./clearApplicationData");
  console.warn("[wipe] Clearing all local application data…");
  await clearApplicationData();
  return true;
}
