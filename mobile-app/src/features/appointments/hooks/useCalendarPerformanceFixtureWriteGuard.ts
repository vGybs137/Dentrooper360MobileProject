import { useEffect } from "react";
import { useDatabase } from "@nozbe/watermelondb/react";

import { clinicDatabaseManager } from "@/core/database";

import { calendarPerformanceFixtureWriteGuard } from "../utils/calendarPerformanceFixtureWriteGuard";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";

/**
 * While the measurement overlay is mounted, rewrite tracked fixture edits and
 * soft-deletes so they cannot enter synchronization.
 */
export function useCalendarPerformanceFixtureWriteGuard(): void {
  const database = useDatabase();

  useEffect(() => {
    if (!isCalendarPerformanceBaselineEnabled()) {
      return;
    }

    const clinicId = clinicDatabaseManager.getActiveCustomerId();
    if (!clinicId) {
      return;
    }

    calendarPerformanceFixtureWriteGuard.install(database, clinicId);
    return () => {
      calendarPerformanceFixtureWriteGuard.uninstall();
    };
  }, [database]);
}
