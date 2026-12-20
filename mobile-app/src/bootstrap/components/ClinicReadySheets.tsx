import type { ReactNode } from "react";

import {
  ClinicDatabaseBoundary,
  useIsOnClinicAppRoute,
} from "../providers/ClinicDatabaseBoundary";
import { useClinicSession } from "../providers/ClinicSessionProvider";

/** Sheets call useDatabase(); mount only on clinic routes with a ready DB. */
export function ClinicReadySheets({ children }: { children: ReactNode }) {
  const onClinicRoute = useIsOnClinicAppRoute();
  const { isDatabaseReady } = useClinicSession();
  if (!onClinicRoute || !isDatabaseReady) {
    return null;
  }

  return <ClinicDatabaseBoundary>{children}</ClinicDatabaseBoundary>;
}
