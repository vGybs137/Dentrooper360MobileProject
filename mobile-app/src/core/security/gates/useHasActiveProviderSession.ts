import { isProviderSessionBound } from "../session/isProviderSessionBound";
import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";

/** Reactive form of `hasActiveProviderSession`. */
export function useHasActiveProviderSession(): boolean {
  const user = useAuthStore((state) => state.user);
  const customerId = useAuthStore((state) => state.customerId);
  const session = useProviderSessionStore((state) => state.session);
  const logoutInProgress = useProviderSessionStore((state) => state.logoutInProgress);
  return (
    Boolean(user) &&
    !logoutInProgress &&
    isProviderSessionBound(session, {
      customerId,
      providerId: user?.id ?? null,
      operatorId: user?.operatorId ?? null,
    })
  );
}
