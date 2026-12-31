import { isProviderSessionBound } from "../session/isProviderSessionBound";
import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";

/** A provider session for the saved provider on the active clinic is loaded and not logging out. */
export function hasActiveProviderSession(): boolean {
  const { user, customerId } = useAuthStore.getState();
  const { session, logoutInProgress } = useProviderSessionStore.getState();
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
