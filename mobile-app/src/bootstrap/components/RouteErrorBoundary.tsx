import { type ErrorBoundaryProps } from "expo-router";
import { StyleSheet } from "react-native";

import { Button, ThemedText, ThemedView } from "@/design-system";
import { t } from "@/localization";

/** Lets the user retry a screen that failed to render. The error stays on the device. */
export function RouteErrorBoundary({ retry }: ErrorBoundaryProps) {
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
