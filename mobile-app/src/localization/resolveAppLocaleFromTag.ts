import { isAppLocale } from "./isAppLocale";
import { DEFAULT_LOCALE } from "./locales.constants";
import type { AppLocale } from "./locales.types";

/** Map BCP-47 / device language tags to a supported app locale. */
export function resolveAppLocaleFromTag(
  tag: string | null | undefined,
): AppLocale {
  if (!tag) return DEFAULT_LOCALE;
  const normalized = tag.toLowerCase().replace("_", "-");
  const primary = normalized.split("-")[0] ?? normalized;
  if (isAppLocale(primary)) return primary;
  return DEFAULT_LOCALE;
}
