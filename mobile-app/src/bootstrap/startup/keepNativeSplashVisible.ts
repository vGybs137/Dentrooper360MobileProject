import { SplashScreen } from "expo-router";
import { setOptions } from "expo-splash-screen";

export function keepNativeSplashVisible() {
  SplashScreen.preventAutoHideAsync();
  setOptions({ duration: 400, fade: true });
}
