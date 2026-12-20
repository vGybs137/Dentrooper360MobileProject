import "react-native-gesture-handler";
import "react-native-get-random-values";
import "../../global.css";

import { Stack } from "expo-router";

import { AddAppointmentSheet } from "@/components/schedule/addAppointment";
import { AddPatientSheet } from "@/components/patients/addPatient";
import {
  AppProviders,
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
          <AddAppointmentSheet />
          <AddPatientSheet />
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
