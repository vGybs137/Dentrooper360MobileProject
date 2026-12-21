import { getSessionSnapshot } from "../session/getSessionSnapshot";

/** Current paired clinic customer id (device binding), if any. */
export function getPairedCustomerId(): string | null {
  return getSessionSnapshot().customerId;
}
