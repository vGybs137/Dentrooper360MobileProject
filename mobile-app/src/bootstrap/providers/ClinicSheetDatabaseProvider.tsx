import { DatabaseProvider } from "@nozbe/watermelondb/react";
import type { ReactNode } from "react";

import { ActivePatientsProvider } from "@/features/patients";

import { useClinicSession } from "./ClinicSessionProvider";

export type ClinicSheetDatabaseProviderProps = {
  children: ReactNode;
};

/**
 * Re-provides WatermelonDB inside BottomSheetModal content.
 * Gorhom portals modal children under BottomSheetModalProvider, so they lose
 * any DatabaseProvider that only wraps the BottomSheetModal host component.
 */
export function ClinicSheetDatabaseProvider({
  children,
}: ClinicSheetDatabaseProviderProps) {
  const { customerId, database, isDatabaseReady } = useClinicSession();

  if (!isDatabaseReady || !database || !customerId) {
    return null;
  }

  return (
    <DatabaseProvider database={database}>
      <ActivePatientsProvider>{children}</ActivePatientsProvider>
    </DatabaseProvider>
  );
}
