import { i18n } from "./i18nClient";

export function t(key: string, options?: Record<string, unknown>): string {
  return i18n.t(key, options);
}
