import { SplashScreen } from "expo-router";

let hidePromise: Promise<void> | null = null;

export function hideNativeSplash() {
  if (!hidePromise) {
    hidePromise = SplashScreen.hideAsync();
  }

  return hidePromise;
}
