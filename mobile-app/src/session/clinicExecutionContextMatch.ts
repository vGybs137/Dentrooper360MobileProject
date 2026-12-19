import { sameCustomerId } from "@/helpers/auth/customerId";

export type ClinicExecutionIdentity = {
  customerId: string;
  userId: string;
  sessionEpoch: number;
  database: object;
};

export type LiveClinicExecutionState = {
  customerId: string | null;
  userId: string | null;
  sessionEpoch: number;
  database: object | null;
  logoutInProgress: boolean;
};

/** True only while the captured clinic, user, database, and session are still active. */
export function clinicExecutionContextMatches(
  captured: ClinicExecutionIdentity,
  live: LiveClinicExecutionState,
): boolean {
  if (live.logoutInProgress) {
    return false;
  }

  if (live.sessionEpoch !== captured.sessionEpoch) {
    return false;
  }

  if (!sameCustomerId(live.customerId, captured.customerId)) {
    return false;
  }

  if (!live.userId || live.userId !== captured.userId) {
    return false;
  }

  return live.database === captured.database;
}
