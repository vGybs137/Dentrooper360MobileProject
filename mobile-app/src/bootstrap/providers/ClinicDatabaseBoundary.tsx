import { DatabaseProvider } from "@nozbe/watermelondb/react";
import type { ReactNode } from "react";
import { useTranslation } from "react-i18next";
import { ActivityIndicator, StyleSheet, View } from "react-native";

import { useIsSwitchingClinic } from "@/core/session";
import {
  Button,
  semantic,
  ThemedText,
  useNativeColors,
} from "@/design-system";
import { ActivePatientsProvider } from "@/features/patients";

import { useClinicSession } from "./ClinicSessionProvider";

/**
 * Watermelon DatabaseProvider for clinic UI.
 * Mount this inside clinic route layouts (tabs / detail stacks) — not around the
 * root auth stack — so pair/login are not remounted and schedule never renders
 * without a provider due to segment timing races.
 */
export function ClinicDatabaseBoundary({ children }: { children: ReactNode }) {
  const { customerId, database, isDatabaseReady, openFailed, retryOpen } =
    useClinicSession();
  const isSwitchingClinic = useIsSwitchingClinic();

  if (!isDatabaseReady || !database || !customerId) {
    // ClinicSwitchOverlay already covers the handoff — avoid a second spinner.
    if (isSwitchingClinic) {
      return <View style={{ flex: 1 }} />;
    }
    return <ClinicSessionOpening failed={openFailed} onRetry={retryOpen} />;
  }

  return (
    <DatabaseProvider database={database}>
      <ClinicSessionSubtree key={customerId}>{children}</ClinicSessionSubtree>
    </DatabaseProvider>
  );
}

function ClinicSessionSubtree({ children }: { children: ReactNode }) {
  return <ActivePatientsProvider>{children}</ActivePatientsProvider>;
}

function ClinicSessionOpening({
  failed,
  onRetry,
}: {
  failed: boolean;
  onRetry: () => void;
}) {
  const { t } = useTranslation(["auth", "a11y", "common"]);
  const native = useNativeColors();

  return (
    <View
      accessibilityLabel={t("a11y:openingClinic")}
      accessibilityViewIsModal
      style={[
        StyleSheet.absoluteFill,
        {
          backgroundColor: native.surface.default,
          alignItems: "center",
          justifyContent: "center",
          gap: semantic.space.gap.default,
          paddingHorizontal: semantic.space.inline.comfortable,
        },
      ]}
    >
      {failed ? null : (
        <ActivityIndicator color={native.brand.default} size="large" />
      )}
      <ThemedText align="center" className="font-semibold" variant="body">
        {failed ? t("auth:clinic.openFailed") : t("auth:clinic.opening")}
      </ThemedText>
      {failed ? (
        <Button
          label={t("common:actions.retry")}
          onPress={onRetry}
          tone="brand"
        />
      ) : null}
    </View>
  );
}
