import * as Sentry from "@sentry/react-native";
import { isRunningInExpoGo } from "expo";

import {
  scrubBreadcrumb,
  scrubSentryEvent,
  scrubSentryLog,
} from "@/observability/scrubSentryPayload";

const dsn = process.env.EXPO_PUBLIC_SENTRY_DSN?.trim() ?? "";

/**
 * Navigation spans for expo-router. Registered from the root layout once the
 * navigation container exists.
 */
export const navigationIntegration = Sentry.reactNavigationIntegration({
  enableTimeToInitialDisplay: !isRunningInExpoGo(),
});

export function isSentryEnabled(): boolean {
  return dsn.length > 0;
}

if (!isSentryEnabled()) {
  console.warn(
    "[sentry] EXPO_PUBLIC_SENTRY_DSN is not set. Crashes and logs stay on the device.",
  );
} else {
  Sentry.init({
    dsn,
    environment:
      process.env.EXPO_PUBLIC_SENTRY_ENVIRONMENT?.trim() ||
      (__DEV__ ? "development" : "production"),
    // Clinic records stay out of the default user/IP payload. Staff id is set
    // explicitly after login, without name or email.
    sendDefaultPii: false,
    enableLogs: true,
    logsOrigin: "all",
    tracesSampleRate: __DEV__ ? 1 : 0.2,
    enableNativeFramesTracking: !isRunningInExpoGo(),
    integrations: [navigationIntegration],
    beforeSendLog(log) {
      return scrubSentryLog(log);
    },
    beforeSend(event) {
      return scrubSentryEvent(event);
    },
    beforeBreadcrumb(breadcrumb) {
      return scrubBreadcrumb(breadcrumb);
    },
  });
}
