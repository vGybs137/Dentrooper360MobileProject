import "react-native-gesture-handler";
import "react-native-get-random-values";
import "../../global.css";

import { Stack } from "expo-router";

import { AddAppointmentSheet } from "@/features/appointments";
import { AddPatientSheet } from "@/features/patients";
import {
  AppProviders,
  ClinicSheetDatabaseProvider,
  initializeApplication,
  RouteErrorBoundary,
  useAppLifecycle,
} from "@/bootstrap";

initializeApplication();

function RootLayout() {
  useAppLifecycle();
  return (
    <AppProviders
      clinicSheets={
        <>
          <AddAppointmentSheet SheetProviders={ClinicSheetDatabaseProvider} />
          <AddPatientSheet SheetProviders={ClinicSheetDatabaseProvider} />
        </>
      }
    >
      <Stack screenOptions={{ headerShown: false }}>
        <Stack.Screen name="index" />
        <Stack.Screen name="(auth)" options={{ animation: "none" }} />
        <Stack.Screen name="(tabs)" />
        <Stack.Screen name="appointments" />
        <Stack.Screen name="patients" />
        <Stack.Screen name="payments" />
        <Stack.Screen name="recalls" />
      </Stack>
    </AppProviders>
  );
}

export { RouteErrorBoundary as ErrorBoundary };

export default RootLayout;
