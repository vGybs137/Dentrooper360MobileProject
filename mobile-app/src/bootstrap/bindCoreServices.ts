import { apiAuthBinding, apiMessagesBinding } from "@/core/api";
import { clinicDatabaseManager, readActiveOperatorScope } from "@/core/database";
import {
  getItem,
  hydrateAuthStore,
  readRequestCredentials,
  setItem,
} from "@/core/security";
import {
  refreshForRequestScope,
  rejectProviderSession,
  sessionMessagesBinding,
  sessionUiBinding,
} from "@/core/session";
import { synchronize } from "@/core/sync";
import { themeStorageBinding } from "@/design-system";
import { localeStorageBinding, t } from "@/localization";

import { sessionUiTeardown } from "./sessionUiTeardown";

/**
 * Binds the core injection points. Must run before the first request,
 * clinic demotion or session change.
 */
export function bindCoreServices(): void {
  themeStorageBinding.bind({ getItem, setItem });
  localeStorageBinding.bind({ getItem, setItem });
  apiMessagesBinding.bind({
    requestFailed: () => t("sync:network.requestFailed"),
    unableToReachServer: () => t("sync:network.unableReach"),
  });
  sessionMessagesBinding.bind({
    sessionRefreshFailed: () => t("errors:auth.sessionRefresh"),
    biometricPrompt: () => t("auth:login.biometricPrompt"),
    biometricEnablePrompt: () => t("auth:login.biometricEnablePrompt"),
    clinicSyncBeforeSwitch: () => t("settings:clinics.error.syncBeforeSwitch"),
    clinicStillPending: () => t("settings:clinics.error.stillPending"),
    clinicColdNeedsOnline: () => t("settings:clinics.error.coldNeedsOnline"),
    clinicSwitchFailed: () => t("settings:clinics.switchErrorGeneric"),
    clinicSessionRequired: () => t("settings:clinics.error.sessionRequired"),
    clinicNoActive: () => t("settings:clinics.error.noActive"),
    clinicSwitchDisabled: () => t("settings:clinics.error.disabled"),
  });
  apiAuthBinding.bind({
    getRequestCredentials: async () => {
      await hydrateAuthStore();
      return readRequestCredentials();
    },
    refreshForScope: refreshForRequestScope,
    rejectProviderSession,
  });
  clinicDatabaseManager.drainBeforeDemote = async (customerId, operatorId) => {
    const scope = readActiveOperatorScope();
    if (
      !scope ||
      scope.customerId !== customerId ||
      scope.operatorId !== operatorId
    ) {
      return;
    }
    await synchronize(customerId);
  };
  sessionUiBinding.bind(sessionUiTeardown);
}
