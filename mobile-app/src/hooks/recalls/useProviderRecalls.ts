import { Q } from "@nozbe/watermelondb";
import type { Database } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";
import dayjs from "dayjs";
import { useMemo } from "react";

import type Appointment from "@/core/database/models/Appointment";
import type Patient from "@/core/database/models/Patient";
import type Recall from "@/core/database/models/Recall";
import { pickLocalizedServiceName, t } from "@/localization";
import {
  formatPatientName,
  patientMatchesSearch,
} from "@/features/patients/utils/patientDisplay";
import {
  compareRecallsByUrgency,
  computeRecallListKpis,
  EMPTY_RECALL_LIST_KPIS,
  getRecallDueBounds,
  type RecallListKpis,
} from "@/helpers/recalls/recallKpis";
import { fetchRecordsByIds } from "@/core/database/query/fetchRecordsByIds";
import { rawColumnId } from "@/core/database/query/idLookup";
import { useObservedQuery } from "@/core/database/query/useObservedQuery";

import {
  getResolvedLocale,
  useAuthUser,
  useResolvedLocale,
} from "@/stores";
import { useWeekStartsOn } from "@/features/appointments/state/schedulePreferencesStore";

const RECALL_COLUMNS = [
  "patient_id",
  "appointment_id",
  "service_code",
  "service_name_en",
  "service_name_ar",
  "service_name_fr",
  "interval",
  "reminder_interval",
  "date",
  "due_date",
  "note",
  "is_active",
] as const;

const EMPTY_RECALLS: ProviderRecallItem[] = [];

export type ProviderRecallItem = {
  id: string;
  patientId: string;
  patientName: string;
  countryCode: string | null;
  phoneNumber: string | null;
  appointmentId: string | null;
  /** Linked appointment start; used for "Done N days ago". */
  appointmentStartTime: Date | null;
  serviceCode: string | null;
  serviceName: string;
  interval: number;
  reminderInterval: number;
  date: Date;
  dueDate: Date;
  note: string | null;
};

export type UseProviderRecallsResult = {
  recalls: ProviderRecallItem[];
  kpis: RecallListKpis;
  isLoading: boolean;
  error: Error | null;
};

function mapRecall(
  record: Recall,
  patients: Map<string, Patient>,
  appointments: Map<string, Appointment>,
): ProviderRecallItem {
  const patientId = rawColumnId(record, "patient_id") ?? "";
  const patient = patientId ? patients.get(patientId) : undefined;
  const appointmentId = record.appointmentId?.trim() || null;
  const appointment = appointmentId
    ? appointments.get(appointmentId)
    : undefined;

  return {
    id: record.id,
    patientId,
    patientName: patient
      ? formatPatientName(patient) || t("common:patient.unnamed")
      : t("common:patient.unknown"),
    countryCode: patient?.countryCode?.trim() || null,
    phoneNumber: patient?.phoneNumber?.trim() || null,
    appointmentId,
    appointmentStartTime: appointment?.startTime ?? null,
    serviceCode: record.serviceCode,
    serviceName: pickLocalizedServiceName(
      record,
      getResolvedLocale(),
      t("recalls:service.fallback"),
    ),
    interval: record.interval,
    reminderInterval: record.reminderInterval,
    date: record.date,
    dueDate: record.dueDate,
    note: record.note?.trim() || null,
  };
}

async function mapRecalls(
  database: Database,
  records: Recall[],
): Promise<ProviderRecallItem[]> {
  const [patients, appointments] = await Promise.all([
    fetchRecordsByIds<Patient>(
      database,
      "patients",
      records.map((record) => rawColumnId(record, "patient_id")),
    ),
    fetchRecordsByIds<Appointment>(
      database,
      "appointments",
      records.map((record) => record.appointmentId),
    ),
  ]);

  return records.map((record) => mapRecall(record, patients, appointments));
}

export function useProviderRecalls(
  { enabled = true }: { enabled?: boolean } = {},
): UseProviderRecallsResult {
  const database = useDatabase();
  const providerId = useAuthUser()?.id ?? null;
  const weekStartsOn = useWeekStartsOn();
  const locale = useResolvedLocale();
  const isEnabled = Boolean(enabled && providerId);

  const { data, isLoading, error } = useObservedQuery<
    Recall,
    ProviderRecallItem[]
  >({
    enabled: isEnabled,
    deps: [enabled, providerId, locale],
    columns: RECALL_COLUMNS,
    emptyData: EMPTY_RECALLS,
    getQuery: () =>
      database.get<Recall>("recalls").query(
        Q.where("provider_id", providerId!),
        Q.where("is_active", true),
        Q.sortBy("due_date", Q.asc),
      ),
    mapRecords: (records) => mapRecalls(database, records),
  });

  const sortedRecalls = useMemo(() => {
    const bounds = getRecallDueBounds(dayjs(), weekStartsOn);
    return [...data].sort((a, b) => compareRecallsByUrgency(a, b, bounds));
  }, [data, weekStartsOn]);

  const kpis = useMemo(
    () => computeRecallListKpis(sortedRecalls, dayjs(), weekStartsOn),
    [sortedRecalls, weekStartsOn],
  );

  return {
    recalls: sortedRecalls,
    kpis: isEnabled ? kpis : EMPTY_RECALL_LIST_KPIS,
    isLoading,
    error,
  };
}

/** Filter provider recalls by patient name, phone, or service. */
export function filterProviderRecalls(
  recalls: readonly ProviderRecallItem[],
  search: string,
): ProviderRecallItem[] {
  const query = search.trim();
  if (!query) {
    return [...recalls];
  }

  const lowerQuery = query.toLowerCase();

  return recalls.filter((recall) => {
    if (
      patientMatchesSearch(
        {
          displayName: recall.patientName,
          countryCode: recall.countryCode,
          phoneNumber: recall.phoneNumber,
        },
        query,
      )
    ) {
      return true;
    }

    return recall.serviceName.toLowerCase().includes(lowerQuery);
  });
}
