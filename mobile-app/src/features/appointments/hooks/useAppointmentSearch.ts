import { Q } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, useMemo, useState } from "react";

import type { Appointment, AppointmentType } from "@/core/database";
import { useAuthUser } from "@/core/security";
import { pickLocalizedName, t, useResolvedLocale } from "@/localization";

import { DEFAULT_APPOINTMENT_SEARCH_TIME_WINDOW } from "../constants/appointmentSearch.constants";
import type {
  AppointmentSearchCustomRange,
  AppointmentSearchTimeWindow,
} from "../constants/appointmentSearch.types";
import type { MonthDayEventPreview } from "../types";
import { resolveAppointmentSearchTimeRange } from "../utils/resolveAppointmentSearchTimeRange";

function matchesSubjectSearch(subject: string, query: string): boolean {
  const normalizedQuery = query.trim().toLowerCase();
  if (!normalizedQuery) {
    return false;
  }

  return subject.trim().toLowerCase().includes(normalizedQuery);
}

function toPreview(
  appointment: Appointment,
  types: Map<string, { color: string | null; name: string }>,
): MonthDayEventPreview {
  const type = appointment.typeId ? types.get(appointment.typeId) : undefined;

  return {
    id: appointment.id,
    title:
      appointment.subject?.trim() || t("schedule:add.defaultSubject"),
    color: type?.color ?? null,
    typeName: type?.name ?? null,
    startTime: appointment.startTime.getTime(),
    endTime: appointment.endTime.getTime(),
  };
}

export type AppointmentSearchTypeOption = {
  id: string;
  name: string;
  color: string | null;
};

export type UseAppointmentSearchResult = {
  results: MonthDayEventPreview[];
  typeOptions: AppointmentSearchTypeOption[];
  isLoading: boolean;
  error: Error | null;
};

function buildSearchAppointmentsQuery(
  database: ReturnType<typeof useDatabase>,
  providerId: string,
  rangeStartMs: number | null,
  rangeEndMs: number | null,
) {
  const providerClause = Q.where("provider_id", providerId);
  if (rangeStartMs != null && rangeEndMs != null) {
    return database.get<Appointment>("appointments").query(
      providerClause,
      Q.where("start_time", Q.gte(rangeStartMs)),
      Q.where("start_time", Q.lt(rangeEndMs)),
      Q.sortBy("start_time", Q.desc),
    );
  }
  return database.get<Appointment>("appointments").query(providerClause, Q.sortBy("start_time", Q.desc));
}

function buildSearchTypeOptions(
  types: Map<string, { color: string | null; name: string }>,
): AppointmentSearchTypeOption[] {
  return Array.from(types.entries())
    .map(([id, type]) => ({ id, name: type.name, color: type.color }))
    .filter((type) => type.name.length > 0)
    .sort((a, b) => a.name.localeCompare(b.name));
}

function filterSearchResults(
  appointments: Appointment[],
  query: string,
  selectedTypeIds: readonly string[],
  types: Map<string, { color: string | null; name: string }>,
): MonthDayEventPreview[] {
  const trimmedQuery = query.trim();
  const hasQuery = trimmedQuery.length > 0;
  const hasTypeFilter = selectedTypeIds.length > 0;
  if (!hasQuery && !hasTypeFilter) return [];
  const selectedTypeIdSet = new Set(selectedTypeIds);
  return appointments
    .filter((appointment) => {
      if (hasTypeFilter && (!appointment.typeId || !selectedTypeIdSet.has(appointment.typeId))) return false;
      if (hasQuery && !matchesSubjectSearch(appointment.subject ?? "", trimmedQuery)) return false;
      return true;
    })
    .map((appointment) => toPreview(appointment, types));
}

/** Live appointment search filtered by subject, types, and optional time window. */
export function useAppointmentSearch(
  query: string,
  selectedTypeIds: readonly string[] = [],
  timeWindow: AppointmentSearchTimeWindow = DEFAULT_APPOINTMENT_SEARCH_TIME_WINDOW,
  customRange: AppointmentSearchCustomRange | null = null,
): UseAppointmentSearchResult {
  const database = useDatabase();
  const locale = useResolvedLocale();
  const providerId = useAuthUser()?.id ?? null;
  const [appointments, setAppointments] = useState<Appointment[]>([]);
  const [types, setTypes] = useState(new Map<string, { color: string | null; name: string }>());
  const [isLoading, setIsLoading] = useState(Boolean(providerId));
  const [error, setError] = useState<Error | null>(null);

  const timeRange = useMemo(
    () => resolveAppointmentSearchTimeRange(timeWindow, new Date(), customRange),
    [customRange, timeWindow],
  );
  const rangeStartMs = timeRange?.startMs ?? null;
  const rangeEndMs = timeRange?.endMs ?? null;
  const searchScope = [database, locale, providerId, rangeStartMs, rangeEndMs];
  const [prevScope, setPrevScope] = useState(searchScope);
  if (searchScope.some((val, idx) => !Object.is(val, prevScope[idx]))) {
    setPrevScope(searchScope);
    if (!providerId) setAppointments([]);
    setIsLoading(Boolean(providerId));
    setError(null);
  }

  useEffect(() => {
    if (!providerId) return;
    const appointmentsSubscription = buildSearchAppointmentsQuery(database, providerId, rangeStartMs, rangeEndMs)
      .observeWithColumns(["patient_id", "type_id", "location_id", "subject", "status", "description", "start_time", "end_time"])
      .subscribe({
        next: (records) => {
          setAppointments(records);
          setIsLoading(false);
        },
        error: (err) => {
          setError(err instanceof Error ? err : new Error(String(err)));
          setIsLoading(false);
        },
      });

    const typesSubscription = database
      .get<AppointmentType>("appointment_types")
      .query()
      .observe()
      .subscribe({
        next: (records) => {
          const next = new Map<string, { color: string | null; name: string }>();
          for (const type of records) {
            next.set(type.id, { color: type.color ?? null, name: pickLocalizedName(type, locale) });
          }
          setTypes(next);
        },
        error: (err) => {
          setTypes(new Map());
          setError(err instanceof Error ? err : new Error(String(err)));
        },
      });

    return () => {
      appointmentsSubscription.unsubscribe();
      typesSubscription.unsubscribe();
    };
  }, [database, locale, providerId, rangeEndMs, rangeStartMs]);

  const typeOptions = useMemo(() => buildSearchTypeOptions(types), [types]);
  const results = useMemo(
    () => filterSearchResults(appointments, query, selectedTypeIds, types),
    [appointments, query, selectedTypeIds, types],
  );

  return { results, typeOptions, isLoading, error };
}
