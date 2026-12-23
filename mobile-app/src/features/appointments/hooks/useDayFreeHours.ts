import { Q } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, useMemo, useState } from "react";

import type { Appointment } from "@/core/database";
import { useAuthUser } from "@/core/security";
import { t } from "@/localization";

import { useHourFormat } from "../state/schedulePreferencesStore";
import { parseDayKey, toDayKey, toLocalDate } from "../utils/calendar";
import { computeDayFreeIntervals } from "../utils/computeDayFreeIntervals";
import type { DayBusyInterval } from "../utils/dayFreeHours.types";
import { formatDayFreeHourLabels } from "../utils/formatDayFreeHourLabels";
import { selectionOutsideWorkingHours } from "../utils/selectionOutsideWorkingHours";
import { selectionOverlapsBusyIntervals } from "../utils/selectionOverlapsBusyIntervals";

import { useUserScheduleHours } from "./useUserScheduleHours";

type UseDayFreeHoursOptions = {
  enabled?: boolean;
  excludeAppointmentId?: string | null;
  selectionStart?: Date | null;
  selectionEnd?: Date | null;
};

function resolveDayFreeHourLabels(
  isLoading: boolean,
  error: Error | null,
  dayHours: { startHour: number; endHour: number } | null,
  freeIntervals: ReturnType<typeof computeDayFreeIntervals>,
  dayStartMs: number,
  hourFormat: ReturnType<typeof useHourFormat>,
): string[] {
  if (isLoading) return [t("schedule:freeHours.loading")];
  if (error) return [t("schedule:freeHours.loadError")];
  if (!dayHours) return [t("schedule:freeHours.noWorkingHours")];
  if (freeIntervals.length === 0) return [t("schedule:freeHours.noFreeTime")];
  return formatDayFreeHourLabels(freeIntervals, dayStartMs, hourFormat);
}

export function useDayFreeHours(
  date: Date,
  {
    enabled = true,
    excludeAppointmentId = null,
    selectionStart = null,
    selectionEnd = null,
  }: UseDayFreeHoursOptions = {},
) {
  const database = useDatabase();
  const user = useAuthUser();
  const hourFormat = useHourFormat();
  const { hoursForDayKey } = useUserScheduleHours();
  const [events, setEvents] = useState<DayBusyInterval[]>([]);
  const [isLoading, setIsLoading] = useState(enabled);
  const [error, setError] = useState<Error | null>(null);

  const dayKey = useMemo(() => toDayKey(date), [date]);
  const dayHours = useMemo(() => hoursForDayKey(dayKey), [dayKey, hoursForDayKey]);
  const dayStartMs = useMemo(() => toLocalDate(parseDayKey(dayKey)).getTime(), [dayKey]);
  const dayEndMs = dayStartMs + 24 * 60 * 60 * 1000;
  const providerId = user?.id ?? null;
  const queryScope = [database, dayEndMs, dayStartMs, enabled, excludeAppointmentId, providerId];
  const [prevScope, setPrevScope] = useState(queryScope);
  if (queryScope.some((val, idx) => !Object.is(val, prevScope[idx]))) {
    setPrevScope(queryScope);
    const active = enabled ? Boolean(providerId) : false;
    if (!active) setEvents([]);
    setIsLoading(active);
    setError(null);
  }

  useEffect(() => {
    if (!enabled || !providerId) return;

    const subscription = database
      .get<Appointment>("appointments")
      .query(
        Q.where("provider_id", providerId),
        Q.where("start_time", Q.gte(dayStartMs)),
        Q.where("start_time", Q.lt(dayEndMs)),
      )
      .observeWithColumns(["start_time", "end_time"])
      .subscribe({
        next: (records) => {
          setEvents(
            records
              .filter((record) => record.id !== excludeAppointmentId)
              .map((record) => ({ startTime: record.startTime.getTime(), endTime: record.endTime.getTime() })),
          );
          setIsLoading(false);
          setError(null);
        },
        error: (err) => {
          setEvents([]);
          setIsLoading(false);
          setError(err instanceof Error ? err : new Error(String(err)));
        },
      });

    return () => {
      subscription.unsubscribe();
    };
  }, [database, dayEndMs, dayStartMs, enabled, excludeAppointmentId, providerId]);

  const freeIntervals = useMemo(
    () => (dayHours && !error ? computeDayFreeIntervals(events, dayHours.startHour, dayHours.endHour, dayStartMs) : []),
    [dayHours, dayStartMs, error, events],
  );
  const labels = useMemo(
    () => resolveDayFreeHourLabels(isLoading, error, dayHours, freeIntervals, dayStartMs, hourFormat),
    [dayHours, error, freeIntervals, hourFormat, isLoading, dayStartMs],
  );
  const overlapsSelection = useMemo(
    () => (selectionStart && selectionEnd ? selectionOverlapsBusyIntervals(selectionStart.getTime(), selectionEnd.getTime(), events) : false),
    [events, selectionEnd, selectionStart],
  );
  const outsideWorkingHours = useMemo(
    () => (selectionStart && selectionEnd ? selectionOutsideWorkingHours(selectionStart.getTime(), selectionEnd.getTime(), dayStartMs, dayHours) : false),
    [dayHours, dayStartMs, selectionEnd, selectionStart],
  );

  return { labels, isLoading, error, freeIntervals, overlapsSelection, outsideWorkingHours };
}
