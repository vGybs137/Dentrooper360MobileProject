import { useAuthStore } from "../state/authStore";

/**
 * Route/auth gate predicate for paired device state.
 */
export function isDevicePaired(
  customerId = useAuthStore.getState().customerId,
): boolean {
  return Boolean(customerId);
}
