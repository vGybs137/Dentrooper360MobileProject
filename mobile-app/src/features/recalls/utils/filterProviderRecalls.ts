import { patientMatchesSearch } from "@/features/patients";

import type { ProviderRecallItem } from "../hooks/useProviderRecalls";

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
