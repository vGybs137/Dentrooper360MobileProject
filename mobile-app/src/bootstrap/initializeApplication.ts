import { bindCoreServices } from "./bindCoreServices";
import { bindFeatureServices } from "./bindFeatureServices";
import { keepNativeSplashVisible } from "./startup/keepNativeSplashVisible";

/** Module-scope startup for the root layout: injection points, then the native splash hold. */
export function initializeApplication(): void {
  bindCoreServices();
  bindFeatureServices();
  keepNativeSplashVisible();
}
