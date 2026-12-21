import dayjs from "dayjs";
import "dayjs/locale/ar";
import "dayjs/locale/fr";
import i18next from "i18next";
import { initReactI18next } from "react-i18next";

import { isAppLocale } from "./isAppLocale";
import { DEFAULT_LOCALE } from "./locales.constants";
import type { AppLocale } from "./locales.types";
import {
  TRANSLATION_NAMESPACES,
  TRANSLATION_RESOURCES,
} from "./resources/translationResources.constants";

const DAYJS_LOCALE: Record<AppLocale, string> = {
  en: "en",
  fr: "fr",
  ar: "ar",
};

const i18n = i18next;

void i18n.use(initReactI18next).init({
  resources: TRANSLATION_RESOURCES,
  lng: DEFAULT_LOCALE,
  fallbackLng: DEFAULT_LOCALE,
  supportedLngs: ["en", "fr", "ar"],
  ns: [...TRANSLATION_NAMESPACES],
  defaultNS: "common",
  interpolation: {
    escapeValue: false,
  },
  returnNull: false,
  compatibilityJSON: "v4",
});

dayjs.locale(DAYJS_LOCALE[DEFAULT_LOCALE]);

export async function changeAppLanguage(locale: AppLocale): Promise<void> {
  if (!isAppLocale(locale)) return;
  if (i18n.language !== locale) {
    await i18n.changeLanguage(locale);
  }
  dayjs.locale(DAYJS_LOCALE[locale]);
}

export { i18n };
