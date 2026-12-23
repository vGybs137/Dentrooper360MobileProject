import type { AppLocale } from "./locales.types";

export type LocalizedServiceNameFields = {
  serviceNameEn?: string | null;
  serviceNameAr?: string | null;
  serviceNameFr?: string | null;
};

function firstNonEmpty(
  ...values: (string | null | undefined)[]
): string | undefined {
  for (const value of values) {
    const trimmed = value?.trim();
    if (trimmed) return trimmed;
  }
  return undefined;
}

export function pickLocalizedServiceName(
  record: LocalizedServiceNameFields | null | undefined,
  locale: AppLocale,
  fallback = "",
): string {
  if (!record) return fallback;
  const { serviceNameEn, serviceNameAr, serviceNameFr } = record;
  if (locale === "ar") {
    return firstNonEmpty(serviceNameAr, serviceNameEn, serviceNameFr) ?? fallback;
  }
  if (locale === "fr") {
    return firstNonEmpty(serviceNameFr, serviceNameEn, serviceNameAr) ?? fallback;
  }
  return firstNonEmpty(serviceNameEn, serviceNameFr, serviceNameAr) ?? fallback;
}
