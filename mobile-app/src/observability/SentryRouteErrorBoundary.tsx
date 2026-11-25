import * as Sentry from "@sentry/react-native";
import { type ErrorBoundaryProps } from "expo-router";
import { useEffect } from "react";
import { StyleSheet } from "react-native";

import { Button, ThemedText, ThemedView } from "@/components/ui";
import { t } from "@/i18n";

/** Reports a failed route to Sentry and lets the user retry that screen. */
export function SentryRouteErrorBoundary({
  error,
  retry,
}: ErrorBoundaryProps) {
  useEffect(() => {
    Sentry.captureException(error);
  }, [error]);

  return (
    <ThemedView style={styles.screen}>
      <ThemedText variant="title">{t("errors.unexpected")}</ThemedText>
      <ThemedText style={styles.message}>{t("pleaseTryAgain")}</ThemedText>
      <Button label={t("actions.tryAgain")} onPress={retry} />
    </ThemedView>
  );
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    paddingHorizontal: 24,
    gap: 12,
  },
  message: {
    textAlign: "center",
  },
});
