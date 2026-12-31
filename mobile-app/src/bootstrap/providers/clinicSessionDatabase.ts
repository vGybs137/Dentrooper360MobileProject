import { sameCustomerId } from "@/shared";

/**
 * Chooses the clinic database the UI may render.
 * A connection the manager already opened counts even when React has not
 * copied it into state yet — otherwise the clinic screen stays on the opener.
 */
export function selectClinicSessionDatabase<T>(input: {
  customerId: string | null;
  operatorId?: string | null;
  hasHydrated: boolean;
  readyCustomerId: string | null;
  readyOperatorId?: string | null;
  stateDatabase: T | null;
  managerCustomerId: string | null;
  managerOperatorId?: string | null;
  managerDatabase: T | null;
}): T | null {
  const {
    customerId,
    operatorId,
    hasHydrated,
    readyCustomerId,
    readyOperatorId,
    stateDatabase,
    managerCustomerId,
    managerOperatorId,
    managerDatabase,
  } = input;

  if (!customerId || !operatorId) {
    return null;
  }

  if (
    managerCustomerId != null &&
    !sameCustomerId(managerCustomerId, customerId)
  ) {
    return null;
  }

  if (
    managerOperatorId != null &&
    managerOperatorId !== operatorId
  ) {
    return null;
  }

  if (
    stateDatabase &&
    readyCustomerId != null &&
    sameCustomerId(readyCustomerId, customerId) &&
    readyOperatorId === operatorId
  ) {
    return stateDatabase;
  }

  if (
    hasHydrated &&
    managerDatabase &&
    managerCustomerId != null &&
    sameCustomerId(managerCustomerId, customerId) &&
    managerOperatorId === operatorId
  ) {
    return managerDatabase;
  }

  return null;
}
