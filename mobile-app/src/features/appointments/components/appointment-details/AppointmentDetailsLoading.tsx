import { ActivityIndicator } from "react-native";

import { ThemedView, useNativeColors } from "@/design-system";

export function AppointmentDetailsLoading() {
  const native = useNativeColors();

  return (
    <ThemedView
      contentClassName="items-center justify-center"
      inset="none"
      padBottom={false}
      scroll={false}
      variant="screen"
    >
      <ActivityIndicator color={native.brand.default} />
    </ThemedView>
  );
}
