import { APP_LOCALES } from "./locales.constants";
import type { AppLocale } from "./locales.types";

export function isAppLocale(value: string): value is AppLocale {
  return (APP_LOCALES as readonly string[]).includes(value);
}
