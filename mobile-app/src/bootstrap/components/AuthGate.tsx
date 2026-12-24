import { type Href, Redirect, useRouter } from "expo-router";
import { type ReactNode, useEffect } from "react";

import {
  resolveAuthGateState,
  useAuthStore,
  useHasActiveProviderSession,
  useHasHydrated,
  type AuthGateState,
} from "@/core/security";

type AuthGateProps = {
  children: ReactNode;
  /** When true, render nothing while redirecting instead of children. */
  blockUntilReady?: boolean;
};

function destinationForGate(state: AuthGateState): Href | null {
  switch (state) {
    case "needs_pairing":
      return "/(auth)/onboarding" as Href;
    case "needs_login":
    case "needs_unlock":
      // Unlock is handled on the splash/index route; protected layouts send
      // restorably saved sessions back through index.
      return "/" as Href;
    case "authenticated":
      return null;
  }
}

/**
 * Protects clinic app routes. A live access token or an in-memory offline
 * grant (saved clinic, vaulted refresh credential, no token on the wire) is
 * required.
 */
export function AuthGate({ children, blockUntilReady = true }: AuthGateProps) {
  const hasHydrated = useHasHydrated();
  const accessToken = useAuthStore((s) => s.accessToken);
  const customerId = useAuthStore((s) => s.customerId);
  const user = useAuthStore((s) => s.user);
  const hasRefreshCredential = useAuthStore((s) => s.hasRefreshCredential);
  const offlineAccessGranted = useAuthStore((s) => s.offlineAccessGranted);
  const hasProviderSession = useHasActiveProviderSession();
  const router = useRouter();

  const gate = resolveAuthGateState();
  const redirectTo = destinationForGate(gate);

  useEffect(() => {
    if (!hasHydrated || !redirectTo) {
      return;
    }

    router.replace(redirectTo);
  }, [
    accessToken,
    customerId,
    hasHydrated,
    hasProviderSession,
    hasRefreshCredential,
    offlineAccessGranted,
    redirectTo,
    router,
    user,
  ]);

  if (!hasHydrated) {
    return blockUntilReady ? null : <>{children}</>;
  }

  if (redirectTo) {
    return <Redirect href={redirectTo} />;
  }

  return <>{children}</>;
}
