import { getSessionSnapshot, setPairedCustomerId } from "@/core/security/session/sessionVault";

export {
  clearDeviceId,
  getDeviceInfo,
  getOrCreateDeviceId,
} from "@/core/security/pairing/deviceId";

export { setPairedCustomerId };

/** Current paired clinic customer id (device binding), if any. */
export function getPairedCustomerId(): string | null {
  return getSessionSnapshot().customerId;
}
