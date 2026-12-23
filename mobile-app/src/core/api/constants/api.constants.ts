import Constants from "expo-constants";
import { Platform } from "react-native";

import { PRODUCTION_API_URL } from "./apiBaseUrl.constants";
import { resolveApiBaseUrl } from "./resolveApiBaseUrl";

export { PRODUCTION_API_URL };

function getExpoDevHost(): string | null {
  const hostUri = Constants.expoConfig?.hostUri;
  if (!hostUri) {
    return null;
  }

  const host = hostUri.split(":")[0]?.trim();
  return host || null;
}

export const API_BASE_URL = resolveApiBaseUrl({
  isDev: __DEV__,
  platform: Platform.OS,
  configuredUrl: process.env.EXPO_PUBLIC_API_URL,
  expoHost: getExpoDevHost(),
});

export const API_TIMEOUT_MS = 30_000;
