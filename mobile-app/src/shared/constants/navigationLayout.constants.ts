import { Platform } from "react-native";

export const BOTTOM_TAB_INSET =
  Platform.select({
    ios: 50,
    android: 80,
    web: 80,
    default: 80,
  }) ?? 80;
