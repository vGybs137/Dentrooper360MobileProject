import * as LocalAuthentication from "expo-local-authentication";
import { Platform } from "react-native";

/**
 * Face ID, fingerprint, or device passcode. Does not read or write tokens.
 * Android accepts Class 3 biometrics only; the OS passcode remains the fallback.
 */
export async function authenticateDeviceOwner(
  promptMessage: string,
): Promise<boolean> {
  if (Platform.OS !== "ios" && Platform.OS !== "android") {
    return false;
  }

  try {
    const result = await LocalAuthentication.authenticateAsync({
      promptMessage,
      biometricsSecurityLevel: "strong",
      disableDeviceFallback: false,
    });
    return result.success;
  } catch {
    return false;
  }
}
