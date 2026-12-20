import { Stack } from "expo-router";

import { AuthGate, ClinicDatabaseBoundary } from "@/bootstrap";

export default function AppointmentsLayout() {
  return (
    <AuthGate>
      <ClinicDatabaseBoundary>
        <Stack screenOptions={{ headerShown: false }} />
      </ClinicDatabaseBoundary>
    </AuthGate>
  );
}
