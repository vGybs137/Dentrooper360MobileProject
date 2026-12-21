import { useEffect, useMemo, useState } from "react";
import { Q } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";

import type { ProviderWorkingHours } from "@/core/database";
import { useAuthUser } from "@/core/security";

import type { DayKey, WeekdayIndex } from "../utils/calendar";
import { buildHoursByWeekday } from "../utils/buildHoursByWeekday";
import { hoursForDayKey as resolveHoursForDayKey } from "../utils/hoursForDayKey";
import { hoursForWeekday as resolveHoursForWeekday } from "../utils/hoursForWeekday";
import type { ScheduleHourRange } from "../utils/scheduleHours.types";
import { scheduleHoursEnvelope } from "../utils/scheduleHoursEnvelope";

export type UserScheduleHours = ScheduleHourRange;

export type UseUserScheduleHoursResult = {
  /** Per-weekday ranges from `provider_working_hours` (0 = Sunday). */
  hoursByWeekday: Partial<Record<WeekdayIndex, ScheduleHourRange>>;
  /** True when the provider has at least one working-hours row. */
  hasConfiguredHours: boolean;
  /** Union window across open weekdays (week gutter / shared Y-axis). */
  envelope: ScheduleHourRange;
  /** Convenience: same as `envelope` for callers that still expect a single range. */
  startHour: number;
  endHour: number;
  error: Error | null;
  hoursForWeekday: (weekday: WeekdayIndex) => ScheduleHourRange | null;
  hoursForDayKey: (dayKey: DayKey) => ScheduleHourRange | null;
};

/** Working hours from synced `provider_working_hours`, keyed by weekday. */
export function useUserScheduleHours(): UseUserScheduleHoursResult {
  const database = useDatabase();
  const user = useAuthUser();
  const [rows, setRows] = useState<ProviderWorkingHours[]>([]);
  const [error, setError] = useState<Error | null>(null);
  const providerId = user?.id ?? null;
  const [prevScope, setPrevScope] = useState({ database, providerId });
  if (
    prevScope.database !== database ||
    prevScope.providerId !== providerId
  ) {
    setPrevScope({ database, providerId });
    if (!providerId) {
      setRows([]);
      setError(null);
    }
  }

  useEffect(() => {
    if (!providerId) {
      return;
    }

    const collection = database.collections.get<ProviderWorkingHours>(
      "provider_working_hours",
    );
    const query = collection.query(Q.where("provider_id", providerId));
    const subscription = query.observe().subscribe({
      next: (nextRows) => {
        setRows(nextRows);
        setError(null);
      },
      error: (err) => {
        setRows([]);
        setError(err instanceof Error ? err : new Error(String(err)));
      },
    });
    return () => subscription.unsubscribe();
  }, [database, providerId]);

  return useMemo(() => {
    const hoursByWeekday = buildHoursByWeekday(rows);
    const hasConfiguredHours = Object.keys(hoursByWeekday).length > 0;
    const envelope = scheduleHoursEnvelope(hoursByWeekday);

    return {
      hoursByWeekday,
      hasConfiguredHours,
      envelope,
      startHour: envelope.startHour,
      endHour: envelope.endHour,
      error,
      hoursForWeekday: (weekday: WeekdayIndex) =>
        resolveHoursForWeekday(hoursByWeekday, weekday, hasConfiguredHours),
      hoursForDayKey: (dayKey: DayKey) =>
        resolveHoursForDayKey(hoursByWeekday, dayKey, hasConfiguredHours),
    };
  }, [error, rows]);
}
