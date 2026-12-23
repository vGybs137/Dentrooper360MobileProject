import { Platform } from "react-native";

import { BOTTOM_TAB_INSET } from "../constants/navigationLayout.constants";

export function getWebTabBarInset(rootSegment: string | undefined): number {
  return Platform.OS === "web" && rootSegment === "(tabs)"
    ? BOTTOM_TAB_INSET
    : 0;
}
