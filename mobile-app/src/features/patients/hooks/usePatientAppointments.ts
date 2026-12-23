import { Q } from "@nozbe/watermelondb";
import type { Database } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";

import {
  fetchRecordsByIds,
  useObservedQuery,
  type Appointment,
  type AppointmentType,
} from "@/core/database";
import { useAuthUser } from "@/core/security";
import { pickLocalizedName, t, useResolvedLocale } from "@/localization";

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
