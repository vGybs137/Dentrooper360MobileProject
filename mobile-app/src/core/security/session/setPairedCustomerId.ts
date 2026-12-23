import { useAuthStore } from "../state/authStore";

export function setPairedCustomerId(customerId: string | null): void {
  useAuthStore.getState().setCustomerId(customerId);
}
