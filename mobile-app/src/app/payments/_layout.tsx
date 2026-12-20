import { Stack } from "expo-router";

import { AuthGate, ClinicDatabaseBoundary } from "@/bootstrap";

export default function PaymentsLayout() {
  return (
    <AuthGate>
      <ClinicDatabaseBoundary>
        <Stack screenOptions={{ headerShown: false }} />
      </ClinicDatabaseBoundary>
    </AuthGate>
  );
}
