import { AppTabs, AuthGate, ClinicDatabaseBoundary } from "@/bootstrap";

export default function TabsLayout() {
  return (
    <AuthGate>
      <ClinicDatabaseBoundary>
        <AppTabs />
      </ClinicDatabaseBoundary>
    </AuthGate>
  );
}
