import { sameCustomerId } from "@/helpers/auth/customerId";

/**
 * Chooses the clinic database the UI may render.
 * A connection the manager already opened counts even when React has not
 * copied it into state yet — otherwise the clinic screen stays on the opener.
 */
export function selectClinicSessionDatabase<T>(input: {
  customerId: string | null;
  hasHydrated: boolean;
  readyCustomerId: string | null;
  stateDatabase: T | null;
  managerCustomerId: string | null;
  managerDatabase: T | null;
}): T | null {
  const {
    customerId,
    hasHydrated,
    readyCustomerId,
    stateDatabase,
    managerCustomerId,
    managerDatabase,
  } = input;

  if (!customerId) {
    return null;
  }

  if (
    managerCustomerId != null &&
    !sameCustomerId(managerCustomerId, customerId)
  ) {
    return null;
  }

  if (
    stateDatabase &&
    readyCustomerId != null &&
    sameCustomerId(readyCustomerId, customerId)
  ) {
    return stateDatabase;
  }

  if (
    hasHydrated &&
    managerDatabase &&
    managerCustomerId != null &&
    sameCustomerId(managerCustomerId, customerId)
  ) {
    return managerDatabase;
  }

  return null;
}
