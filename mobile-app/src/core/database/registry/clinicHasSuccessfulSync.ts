import { getClinicLastSuccessfulSyncAt } from "./getClinicLastSuccessfulSyncAt";

/**
 * True when the clinic has completed at least one successful sync (offline-capable).
 */
export async function clinicHasSuccessfulSync(
  customerId: string,
): Promise<boolean> {
  return (await getClinicLastSuccessfulSyncAt(customerId)) != null;
}
