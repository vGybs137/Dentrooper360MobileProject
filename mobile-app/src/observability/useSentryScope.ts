import * as Sentry from "@sentry/react-native";
import { useEffect } from "react";

import { isSentryEnabled } from "@/observability/sentry";
import { useAuthStore, useCustomerId } from "@/stores";

/**
 * Attaches the signed-in staff id and clinic id to later events and logs.
 * Names and email addresses are not sent.
 */
export function useSentryScope(): void {
  const userId = useAuthStore((state) => state.user?.id ?? null);
  const customerId = useCustomerId();

  useEffect(() => {
    if (!isSentryEnabled()) {
      return;
    }

    const scope = Sentry.getGlobalScope();
    scope.setUser(userId ? { id: userId } : null);

    const clinicId = customerId ?? "";
    scope.setTag("customer_id", clinicId);
    scope.setAttribute("customer_id", clinicId);
  }, [customerId, userId]);
}
