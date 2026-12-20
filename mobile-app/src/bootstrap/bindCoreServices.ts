import { apiAuthBinding } from "@/core/api";
import { clinicDatabaseManager } from "@/core/database";
import { hydrateAuthStore, useAuthStore } from "@/core/security";
import { recycleTokens, sessionUiBinding } from "@/core/session";
import { synchronize } from "@/core/sync";

import { sessionUiTeardown } from "./sessionUiTeardown";

/**
 * Binds the core injection points. Must run before the first request,
 * clinic demotion or session change.
 */
export function bindCoreServices(): void {
  apiAuthBinding.bind({
    getAccessToken: async () => {
      await hydrateAuthStore();
      return useAuthStore.getState().accessToken;
    },
    refreshTokens: async () => {
      await recycleTokens();
    },
  });
  clinicDatabaseManager.drainBeforeDemote = async (customerId) => {
    await synchronize(customerId);
  };
  sessionUiBinding.bind(sessionUiTeardown);
}
