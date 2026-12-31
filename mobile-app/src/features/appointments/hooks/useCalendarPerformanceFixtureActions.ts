import { useDatabase } from "@nozbe/watermelondb/react";

import { useAuthUser } from "@/core/security";

import { clearCalendarPerformanceFixture } from "../services/clearCalendarPerformanceFixture";
import { seedCalendarPerformanceFixture } from "../services/seedCalendarPerformanceFixture";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import type { CalendarPerformanceDataset } from "../utils/calendarPerformance.types";

type UseCalendarPerformanceFixtureActionsOptions = {
  onStatus: (status: string) => void;
};

/** Development-only seed and clear actions for CAL-T-003 fixtures. */
export function useCalendarPerformanceFixtureActions({
  onStatus,
}: UseCalendarPerformanceFixtureActionsOptions) {
  const database = useDatabase();
  const providerId = useAuthUser()?.id ?? null;
  const selectedDayKey = useCalendarSelectionStore(
    (state) => state.selectedDayKey,
  );

  const seedDataset = async (dataset: CalendarPerformanceDataset) => {
    if (!providerId) {
      onStatus("no provider");
      return;
    }
    onStatus(`seeding ${dataset}`);
    try {
      const count = await seedCalendarPerformanceFixture({
        database,
        providerId,
        dataset,
        anchorDayKey: selectedDayKey,
      });
      onStatus(`seeded ${dataset} ${count}`);
    } catch (error) {
      onStatus(error instanceof Error ? error.message : "seed failed");
    }
  };

  const clearFixtures = async () => {
    onStatus("clearing");
    try {
      const count = await clearCalendarPerformanceFixture(database);
      onStatus(`cleared ${count}`);
    } catch (error) {
      onStatus(error instanceof Error ? error.message : "clear failed");
    }
  };

  return { seedDataset, clearFixtures };
}
