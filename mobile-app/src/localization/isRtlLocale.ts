import { RTL_LOCALES } from "./locales.constants";
import type { AppLocale } from "./locales.types";

export function isRtlLocale(locale: AppLocale): boolean {
  return RTL_LOCALES.includes(locale);
}
