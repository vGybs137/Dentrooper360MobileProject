import { useDatabase } from "@nozbe/watermelondb/react";

import { clinicDatabaseManager } from "@/core/database";
import { useAuthUser } from "@/core/security";

import { clearCalendarPerformanceFixture } from "../services/clearCalendarPerformanceFixture";
import { seedCalendarPerformanceFixture } from "../services/seedCalendarPerformanceFixture";
import { useCalendarPerformanceProbeStore } from "../state/calendarPerformanceProbeStore";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import type { CalendarPerformanceDataset } from "../utils/calendarPerformance.types";

type UseCalendarPerformanceFixtureActionsOptions = {
  onStatus: (status: string) => void;
};

/** Seed and clear actions for CAL-T-003 fixtures. */
export function useCalendarPerformanceFixtureActions({
  onStatus,
}: UseCalendarPerformanceFixtureActionsOptions) {
  const database = useDatabase();
  const providerId = useAuthUser()?.id ?? null;
  const selectedDayKey = useCalendarSelectionStore(
    (state) => state.selectedDayKey,
  );
  const isolatedClinicConfirmed = useCalendarPerformanceProbeStore(
    (state) => state.isolatedClinicConfirmed,
  );

  const seedDataset = async (dataset: CalendarPerformanceDataset) => {
    const clinicId = clinicDatabaseManager.getActiveCustomerId();
    if (!providerId) {
      onStatus("no provider");
      return;
    }
    if (!clinicId) {
      onStatus("no clinic");
      return;
    }
    onStatus(`seeding ${dataset}`);
    try {
      const count = await seedCalendarPerformanceFixture({
        database,
        clinicId,
        providerId,
        dataset,
        anchorDayKey: selectedDayKey,
        isolatedClinicConfirmed,
      });
      onStatus(`seeded ${dataset} ${count}`);
    } catch (error) {
      onStatus(error instanceof Error ? error.message : "seed failed");
    }
  };

  const clearFixtures = async () => {
    const clinicId = clinicDatabaseManager.getActiveCustomerId();
    if (!clinicId) {
      onStatus("no clinic");
      return;
    }
    onStatus("clearing");
    try {
      const count = await clearCalendarPerformanceFixture(database, clinicId);
      onStatus(`cleared ${count}`);
    } catch (error) {
      onStatus(error instanceof Error ? error.message : "clear failed");
    }
  };

  return { seedDataset, clearFixtures };
}
