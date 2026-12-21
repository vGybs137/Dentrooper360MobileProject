/**
 * Public settings feature surface: the settings screen composed by the settings
 * tab route and privacy preferences owned by settings.
 */

export { SettingsScreen } from "./screens/SettingsScreen";
export {
  useHideInAppSwitcher,
  usePrivacyPreferencesHasHydrated,
  usePrivacyPreferencesStore,
} from "./state/privacyPreferencesStore";
