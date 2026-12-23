import * as LocalAuthentication from "expo-local-authentication";
import { Platform } from "react-native";

/** Settings toggle: biometrics must be enrolled. Passcode-only devices stay hidden. */
export async function canOfferBiometricLock(): Promise<boolean> {
  if (Platform.OS !== "ios" && Platform.OS !== "android") {
    return false;
  }

  try {
    const [hasHardware, enrolled] = await Promise.all([
      LocalAuthentication.hasHardwareAsync(),
      LocalAuthentication.isEnrolledAsync(),
    ]);
    return hasHardware && enrolled;
  } catch {
    return false;
  }
}
