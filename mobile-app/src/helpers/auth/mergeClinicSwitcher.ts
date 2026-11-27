import { sameCustomerId } from "@/helpers/auth/customerId";

export type MergedClinicRow = {
  customerId: string;
  /** False when the server list succeeded and this clinic is only on the device. */
  isActive: boolean;
  fromServer: boolean;
};

/**
 * Server success: a registry clinic missing from the pairing list cannot be switched to.
 * Server failure, including an older API that 404s this route: keep registry rows switchable.
 */
export function mergeClinicSwitcherRows(
  serverCustomerIds: readonly string[],
  registryCustomerIds: readonly string[],
  serverSucceeded: boolean,
): MergedClinicRow[] {
  const rows: MergedClinicRow[] = serverCustomerIds.map((customerId) => ({
    customerId,
    isActive: true,
    fromServer: true,
  }));

  for (const customerId of registryCustomerIds) {
    if (rows.some((row) => sameCustomerId(row.customerId, customerId))) {
      continue;
    }

    rows.push({
      customerId,
      isActive: !serverSucceeded,
      fromServer: false,
    });
  }

  return rows;
}
