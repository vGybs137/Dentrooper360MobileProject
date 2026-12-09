import { Q } from "@nozbe/watermelondb";
import type { Database } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";

import type Appointment from "@/database/models/Appointment";
import type AppointmentType from "@/database/models/AppointmentType";
import { pickLocalizedName } from "@/helpers/i18n/pickLocalizedName";
import { fetchRecordsByIds } from "@/hooks/data/fetchRecordsByIds";
import { useObservedQuery } from "@/hooks/data/useObservedQuery";
import { t } from "@/i18n";
import { useAuthUser } from "@/stores/authStore";
import { useResolvedLocale } from "@/stores";

const APPOINTMENT_COLUMNS = [
  "subject",
  "status",
  "start_time",
  "end_time",
  "type_id",
] as const;

const EMPTY_APPOINTMENTS: PatientAppointmentItem[] = [];

export type PatientAppointmentItem = {
  id: string;
  subject: string;
  status: string;
  startTime: Date;
  endTime: Date;
  typeName: string | null;
  typeColor: string | null;
};

export type UsePatientAppointmentsResult = {
  appointments: PatientAppointmentItem[];
  isLoading: boolean;
  error: Error | null;
};

async function mapAppointments(
  database: Database,
  records: Appointment[],
  locale: ReturnType<typeof useResolvedLocale>,
): Promise<PatientAppointmentItem[]> {
  const types = await fetchRecordsByIds<AppointmentType>(
    database,
    "appointment_types",
    records.map((record) => record.typeId),
  );

  return records.map((record) => {
    const type = record.typeId ? types.get(record.typeId) : undefined;
    return {
      id: record.id,
      subject: record.subject?.trim() || t("schedule:add.defaultSubject"),
      status: record.status,
      startTime: record.startTime,
      endTime: record.endTime,
      typeName: type ? pickLocalizedName(type, locale) || null : null,
      typeColor: type?.color ?? null,
    };
  });
}

export function usePatientAppointments(
  patientId: string | undefined,
): UsePatientAppointmentsResult {
  const database = useDatabase();
  const locale = useResolvedLocale();
  const providerId = useAuthUser()?.id ?? null;
  const enabled = Boolean(patientId && providerId);

  const { data, isLoading, error } = useObservedQuery<
    Appointment,
    PatientAppointmentItem[]
  >({
    enabled,
    deps: [patientId, providerId, locale],
    columns: APPOINTMENT_COLUMNS,
    emptyData: EMPTY_APPOINTMENTS,
    getQuery: () =>
      database.get<Appointment>("appointments").query(
        Q.where("patient_id", patientId!),
        Q.where("provider_id", providerId!),
        Q.sortBy("start_time", Q.desc),
      ),
    mapRecords: (records) => mapAppointments(database, records, locale),
  });

  return { appointments: data, isLoading, error };
}

/** Next upcoming appointment start time for hero KPIs. */
export function findNextPatientVisit(
  appointments: readonly PatientAppointmentItem[],
): Date | null {
  const now = Date.now();
  const upcoming = appointments
    .filter((item) => item.startTime.getTime() >= now)
    .sort((left, right) => left.startTime.getTime() - right.startTime.getTime());

  return upcoming[0]?.startTime ?? null;
}
