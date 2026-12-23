import { useTranslation } from "react-i18next";

import { ThemedText } from "./ThemedText";
import { ThemedView } from "./ThemedView";

export function SplashAttribution() {
  const { t } = useTranslation("common");

  return (
    <ThemedView align="center" space="compact" variant="stack">
      <ThemedText align="center" tone="muted" variant="label">
        {t("brand.from")}
      </ThemedText>
      <ThemedText align="center" variant="label">
        {t("brand.company")}
      </ThemedText>
    </ThemedView>
  );
}
