import { useCallback } from "react";
import type { LayoutChangeEvent } from "react-native";

import { registerLoginLogoRest } from "../utils/loginLogoRestState";

export function useLoginLogoRestLayout() {
  return useCallback((event: LayoutChangeEvent) => {
    registerLoginLogoRest(
      event.nativeEvent.layout.height,
      event.nativeEvent.layout.y,
    );
  }, []);
}
