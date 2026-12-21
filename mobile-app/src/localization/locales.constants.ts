import type { AppLocale } from "./locales.types";

export const APP_LOCALES = ["en", "fr", "ar"] as const;

export const DEFAULT_LOCALE: AppLocale = "en";

export const RTL_LOCALES: readonly AppLocale[] = ["ar"];

export const LOCALE_DISPLAY_NAMES: Record<AppLocale, string> = {
  en: "English",
  fr: "Français",
  ar: "العربية",
};
