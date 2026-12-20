import { useSegments } from "expo-router";

import { RecallsListScreen } from "@/components/recalls/RecallsListScreen";
import { ThemedView } from "@/design-system";
import { getWebTabBarInset } from "@/constants/navigation";
import { useStableSafeAreaInsets } from "@/shared";

export default function RecallsScreen() {
  const segments = useSegments();
  const insets = useStableSafeAreaInsets();

  return (
    <ThemedView
      bottomInset={getWebTabBarInset(segments[0])}
      edges={["left", "right"]}
      inset="compact"
      padBottom={false}
      scroll={false}
      variant="screen"
      style={{ paddingTop: insets.top }}
    >
      <RecallsListScreen />
    </ThemedView>
  );
}
