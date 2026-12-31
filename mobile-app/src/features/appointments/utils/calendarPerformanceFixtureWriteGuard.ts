import type { Database } from "@nozbe/watermelondb";

import { restoreCalendarPerformanceFixturesAfterWrite } from "../services/restoreCalendarPerformanceFixturesAfterWrite";

import { isCalendarPerformanceBaselineEnabled } from "./isCalendarPerformanceBaselineEnabled";

type DatabaseWrite = Database["write"];

let guardedDatabase: Database | null = null;
let originalWrite: DatabaseWrite | null = null;
let guardedClinicId: string | null = null;
let restoring = false;

/** Keep tracked fixtures local-only after writes on this clinic database. */
export const calendarPerformanceFixtureWriteGuard = {
  install(database: Database, clinicId: string): void {
    if (!isCalendarPerformanceBaselineEnabled()) {
      return;
    }
    if (guardedDatabase === database && guardedClinicId === clinicId) {
      return;
    }

    this.uninstall();
    originalWrite = database.write.bind(database);
    guardedDatabase = database;
    guardedClinicId = clinicId;
    database.write = (async (work, description) => {
      const result = await originalWrite!(work, description);
      if (!restoring && guardedClinicId) {
        restoring = true;
        try {
          await restoreCalendarPerformanceFixturesAfterWrite(
            database,
            guardedClinicId,
          );
        } finally {
          restoring = false;
        }
      }
      return result;
    }) as DatabaseWrite;
  },

  uninstall(): void {
    if (guardedDatabase && originalWrite) {
      guardedDatabase.write = originalWrite;
    }
    guardedDatabase = null;
    originalWrite = null;
    guardedClinicId = null;
    restoring = false;
  },

  isInstalled(): boolean {
    return guardedDatabase != null;
  },
};
