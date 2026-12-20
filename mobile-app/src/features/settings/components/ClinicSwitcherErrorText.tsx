import { View } from "react-native";

import { ThemedText, semantic } from "@/design-system";

export function ClinicSwitcherErrorText({ message }: { message: string }) {
  return (
    <View
      style={{
        paddingHorizontal: semantic.space.inline.comfortable,
        paddingBottom: semantic.space.stack.compact,
      }}
    >
      <ThemedText tone="alert" variant="label">
        {message}
      </ThemedText>
    </View>
  );
}
