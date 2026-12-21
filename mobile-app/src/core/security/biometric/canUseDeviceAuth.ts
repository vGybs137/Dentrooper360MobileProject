import * as LocalAuthentication from "expo-local-authentication";
import { Platform } from "react-native";

/**
 * True when the OS can authenticate the device owner (biometrics or passcode).
 * Web never prompts. No session side effects.
 */
export async function canUseDeviceAuth(): Promise<boolean> {
  if (Platform.OS !== "ios" && Platform.OS !== "android") {
    return false;
  }

  try {
    const [hasHardware, enrolled, level] = await Promise.all([
      LocalAuthentication.hasHardwareAsync(),
      LocalAuthentication.isEnrolledAsync(),
      LocalAuthentication.getEnrolledLevelAsync(),
    ]);
    const passcodeOrBetter = level >= LocalAuthentication.SecurityLevel.SECRET;
    return (hasHardware && enrolled) || passcodeOrBetter;
  } catch {
    return false;
  }
}
