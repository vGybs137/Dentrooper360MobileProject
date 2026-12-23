import { PRODUCTION_API_URL } from "./apiBaseUrl.constants";
import { assertReleaseApiUrl } from "./assertReleaseApiUrl";
import { ReleaseApiUrlError } from "./ReleaseApiUrlError";

const DEFAULT_API_PORT = 5184;
const DEFAULT_API_URL = `http://localhost:${DEFAULT_API_PORT}`;

export type ResolveApiBaseUrlInput = {
  isDev: boolean;
  platform: string;
  configuredUrl: string | undefined;
  expoHost: string | null;
};

function blankToUndefined(value: string | undefined): string | undefined {
  const trimmed = value?.trim();
  return trimmed ? trimmed : undefined;
}

function isLikelyPhoneReachableHost(host: string): boolean {
  return (
    host.startsWith("192.168.") || host === "localhost" || host === "127.0.0.1"
  );
}

function resolveDevApiUrl(expoHost: string | null): string {
  if (expoHost && isLikelyPhoneReachableHost(expoHost)) {
    return `http://${expoHost}:${DEFAULT_API_PORT}`;
  }

  if (expoHost) {
    console.warn(
      `[api] Expo host ${expoHost} is not a shared Wi-Fi address. ` +
        `Set EXPO_PUBLIC_API_URL to your machine's Wi-Fi IP, for example ` +
        `http://192.168.x.x:${DEFAULT_API_PORT}.`,
    );
  }

  return DEFAULT_API_URL;
}

function replaceLoopbackWithAndroidEmulatorHost(url: string): string {
  return url
    .replace("://localhost", "://10.0.2.2")
    .replace("://127.0.0.1", "://10.0.2.2");
}

export function resolveApiBaseUrl(input: ResolveApiBaseUrlInput): string {
  const configured = blankToUndefined(input.configuredUrl);

  if (!input.isDev) {
    if (!configured) {
      return PRODUCTION_API_URL;
    }

    try {
      assertReleaseApiUrl(configured);
    } catch (error) {
      if (!(error instanceof ReleaseApiUrlError)) {
        throw error;
      }

      console.error(
        `[api] ${error.message} This release build will use ${PRODUCTION_API_URL}.`,
      );
      return PRODUCTION_API_URL;
    }

    return configured;
  }

  const selected = configured ?? resolveDevApiUrl(input.expoHost);
  if (input.platform === "android") {
    return replaceLoopbackWithAndroidEmulatorHost(selected);
  }

  return selected;
}
