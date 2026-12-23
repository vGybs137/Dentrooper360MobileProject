import { patientMatchesSearch } from "@/features/patients";

import type { ProviderPaymentItem } from "../hooks/useProviderPayments";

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
