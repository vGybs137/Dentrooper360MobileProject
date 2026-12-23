import { BottomSheetModalProvider } from "@gorhom/bottom-sheet";
import { BlurTargetView } from "expo-blur";
import { type ReactNode, useRef } from "react";
import type { View } from "react-native";
import { GestureHandlerRootView } from "react-native-gesture-handler";

import { ThemeEffects, ThemeSwitchOverlay } from "@/design-system";

import { AppLockOverlay } from "../components/AppLockOverlay";
import { ClinicReadySheets } from "../components/ClinicReadySheets";
import { ClinicSwitchOverlay } from "../components/ClinicSwitchOverlay";
import { ConnectivitySnackbar } from "../components/ConnectivitySnackbar";
import { PrivacyShield } from "../components/PrivacyShield";
import { ClinicSessionProvider } from "./ClinicSessionProvider";
import { I18nProvider } from "./I18nProvider";
import { QueryProvider } from "./QueryProvider";

type AppProvidersProps = {
  /** Root navigator. */
  children: ReactNode;
  /** Clinic-scoped sheets, mounted only on clinic routes once the clinic database is ready. */
  clinicSheets: ReactNode;
};

/** Root provider stack and app-wide overlays. Nesting order is load-bearing. */
export function AppProviders({ children, clinicSheets }: AppProvidersProps) {
  const blurTargetRef = useRef<View>(null);
  return (
    <GestureHandlerRootView style={{ flex: 1 }}>
      <I18nProvider>
        <BlurTargetView ref={blurTargetRef} style={{ flex: 1 }}>
          <QueryProvider>
            <ClinicSessionProvider>
              <ThemeEffects />
              <BottomSheetModalProvider>
                {children}
                <ClinicReadySheets>{clinicSheets}</ClinicReadySheets>
                <ConnectivitySnackbar />
                <ClinicSwitchOverlay />
                <AppLockOverlay />
              </BottomSheetModalProvider>
            </ClinicSessionProvider>
          </QueryProvider>
        </BlurTargetView>
        <ThemeSwitchOverlay blurTargetRef={blurTargetRef} />
        <PrivacyShield />
      </I18nProvider>
    </GestureHandlerRootView>
  );
}
