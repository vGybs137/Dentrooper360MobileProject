import * as Device from "expo-device";
import { Platform } from "react-native";

export function getDeviceInfo() {
  return {
    deviceName: Device.deviceName ?? Device.modelName ?? "Unknown",
    platform: Platform.OS,
    version: Device.osVersion ?? Platform.Version?.toString() ?? null,
  };
}
