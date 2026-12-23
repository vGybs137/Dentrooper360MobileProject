import { I18nManager } from "react-native";

import { getResolvedLocale } from "./localePreferencesStore";
import { isRtlLocale } from "./isRtlLocale";

/** True when layout direction is RTL in React Native or the active app locale is RTL. */
export function isAppRtl(): boolean {
  return I18nManager.isRTL || isRtlLocale(getResolvedLocale());
}
