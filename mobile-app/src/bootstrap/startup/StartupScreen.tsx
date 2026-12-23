import { useTranslation } from "react-i18next";

import { BrandedSplash, Button } from "@/design-system";

import { StartupRecoveryPrompt } from "./StartupRecoveryPrompt";
import { useStartupController } from "./useStartupController";

/** Branded splash shown while startup decides where to route; offers retries when it stalls. */
export function StartupScreen() {
  const { t } = useTranslation("auth");
  const startup = useStartupController();
  const retrySyncLabel = startup.isRetryingSync
    ? t("splash.retryingSync")
    : t("splash.retrySync");

  return (
    <BrandedSplash>
      {startup.showRestoreRetry ? (
        <StartupRecoveryPrompt message={t("splash.unableRestore")}>
          <Button
            disabled={startup.isRestoringOrChecking || startup.isEntering}
            label={
              startup.isRestoringOrChecking
                ? t("splash.retryingRestore")
                : t("splash.retryRestore")
            }
            onPress={startup.retryRestoreOrSession}
            tone="brand"
          />
        </StartupRecoveryPrompt>
      ) : null}
      {startup.showSyncRetry ? (
        <StartupRecoveryPrompt message={t("splash.unableSync")}>
          <Button
            disabled={startup.isRetryingSync || startup.isEntering}
            label={retrySyncLabel}
            onPress={startup.retrySync}
            tone="brand"
          />
        </StartupRecoveryPrompt>
      ) : null}
      {startup.showContinueOffline ? (
        <StartupRecoveryPrompt message={t("splash.unableSyncContinue")}>
          <Button
            disabled={startup.isEntering}
            label={startup.isEntering ? t("splash.opening") : t("splash.continueOffline")}
            onPress={startup.continueOffline}
            tone="brand"
          />
          <Button
            disabled={startup.isRetryingSync || startup.isEntering}
            label={retrySyncLabel}
            onPress={startup.retrySync}
            tone="brand"
            variant="outline"
          />
        </StartupRecoveryPrompt>
      ) : null}
    </BrandedSplash>
  );
}
