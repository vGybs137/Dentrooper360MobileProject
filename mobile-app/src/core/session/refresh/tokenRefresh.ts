import NetInfo, {
  type NetInfoSubscription,
} from "@react-native-community/netinfo";
import {
  AppState,
  type AppStateStatus,
  type NativeEventSubscription,
} from "react-native";

import { TOKEN_REFRESH_CHECK_INTERVAL_MS } from "@/core/security";
import { isDeviceOnline, isNetInfoOnline } from "@/core/sync";

import { shouldRefreshAccessToken } from "./shouldRefreshAccessToken";

let intervalId: ReturnType<typeof setInterval> | null = null;
let appStateSubscription: NativeEventSubscription | null = null;
let netInfoSubscription: NetInfoSubscription | null = null;
let isTickInFlight = false;
let refreshTokens: (() => Promise<unknown>) | null = null;

async function tick() {
  if (isTickInFlight || AppState.currentState !== "active") {
    return;
  }

  if (!(await isDeviceOnline())) {
    return;
  }

  if (!refreshTokens || !shouldRefreshAccessToken()) {
    return;
  }

  isTickInFlight = true;

  try {
    await refreshTokens();
  } catch {
    // A 401 already cleared the session. A timeout or 5xx keeps the refresh token.
  } finally {
    isTickInFlight = false;
  }
}

function handleAppStateChange(nextState: AppStateStatus) {
  if (nextState !== "active") {
    return;
  }

  void tick();
}

/** `refresh` is the session's token recycle; passed in so this module does not import it. */
export function startTokenRefreshService(refresh: () => Promise<unknown>) {
  if (intervalId) {
    return;
  }

  refreshTokens = refresh;
  void tick();
  intervalId = setInterval(() => {
    void tick();
  }, TOKEN_REFRESH_CHECK_INTERVAL_MS);
  appStateSubscription = AppState.addEventListener(
    "change",
    handleAppStateChange,
  );
  netInfoSubscription = NetInfo.addEventListener((state) => {
    if (isNetInfoOnline(state)) {
      void tick();
    }
  });
}

export function stopTokenRefreshService() {
  if (intervalId) {
    clearInterval(intervalId);
    intervalId = null;
  }

  appStateSubscription?.remove();
  appStateSubscription = null;
  netInfoSubscription?.();
  netInfoSubscription = null;
}
