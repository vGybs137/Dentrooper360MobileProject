import { Q } from "@nozbe/watermelondb";
import type { Database } from "@nozbe/watermelondb";
import { useDatabase } from "@nozbe/watermelondb/react";

import type Patient from "@/core/database/models/Patient";
import type Payment from "@/core/database/models/Payment";
import {
  formatPatientName,
  patientMatchesSearch,
} from "@/features/patients/utils/patientDisplay";
import { fetchRecordsByIds } from "@/core/database/query/fetchRecordsByIds";
import { rawColumnId } from "@/core/database/query/idLookup";
import { useObservedQuery } from "@/core/database/query/useObservedQuery";
import { t } from "@/localization";
import { useAuthUser } from "@/core/security/state/authStore";
import { useResolvedLocale } from "@/stores";

const PAYMENT_COLUMNS = [
  "patient_id",
  "amount",
  "currency",
  "date",
  "type",
  "method",
  "description",
  "is_active",
] as const;

const EMPTY_PAYMENTS: ProviderPaymentItem[] = [];

export type ProviderPaymentItem = {
  id: string;
  amount: number;
  currency: string;
  date: Date;
  type: string;
  method: string;
  description: string | null;
  patientId: string;
  patientName: string;
  countryCode: string | null;
  phoneNumber: string | null;
};

export type UseProviderPaymentsResult = {
  payments: ProviderPaymentItem[];
  isLoading: boolean;
  error: Error | null;
};

function mapPayment(
  record: Payment,
  patients: Map<string, Patient>,
): ProviderPaymentItem {
  const patientId = rawColumnId(record, "patient_id") ?? "";
  const patient = patientId ? patients.get(patientId) : undefined;

  return {
    id: record.id,
    amount: record.amount,
    currency: record.currency,
    date: record.date,
    type: record.type,
    method: record.method,
    description: record.description?.trim() || null,
    patientId,
    patientName: patient
      ? formatPatientName(patient) || t("common:patient.unnamed")
      : t("common:patient.unknown"),
    countryCode: patient?.countryCode?.trim() || null,
    phoneNumber: patient?.phoneNumber?.trim() || null,
  };
}

async function mapPayments(
  database: Database,
  records: Payment[],
): Promise<ProviderPaymentItem[]> {
  const patients = await fetchRecordsByIds<Patient>(
    database,
    "patients",
    records.map((record) => rawColumnId(record, "patient_id")),
  );

  return records.map((record) => mapPayment(record, patients));
}

export function useProviderPayments(
  { enabled = true }: { enabled?: boolean } = {},
): UseProviderPaymentsResult {
  const database = useDatabase();
  const providerId = useAuthUser()?.id ?? null;
  const locale = useResolvedLocale();
  const isEnabled = Boolean(enabled && providerId);

  const { data, isLoading, error } = useObservedQuery<
    Payment,
    ProviderPaymentItem[]
  >({
    enabled: isEnabled,
    deps: [enabled, providerId, locale],
    columns: PAYMENT_COLUMNS,
    emptyData: EMPTY_PAYMENTS,
    getQuery: () =>
      database.get<Payment>("payments").query(
        Q.where("provider_id", providerId!),
        Q.where("is_active", true),
        Q.sortBy("date", Q.desc),
      ),
    mapRecords: (records) => mapPayments(database, records),
  });

  return { payments: data, isLoading, error };
}

/** Filter provider payments by patient name or phone. */
export function filterProviderPayments(
  payments: readonly ProviderPaymentItem[],
  search: string,
): ProviderPaymentItem[] {
  const query = search.trim();
  if (!query) {
    return [...payments];
  }

  return payments.filter((payment) =>
    patientMatchesSearch(
      {
        displayName: payment.patientName,
        countryCode: payment.countryCode,
        phoneNumber: payment.phoneNumber,
      },
      query,
    ),
  );
}
