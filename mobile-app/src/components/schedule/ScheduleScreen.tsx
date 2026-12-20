import type { ReactNode } from "react";

import { ThemedView } from "@/design-system";
import { BOTTOM_TAB_INSET } from "@/constants/navigation";
import { monthViewScreenBottomPadding } from "@/helpers/schedule/monthViewLayout";
import { useStableSafeAreaInsets } from "@/helpers/ui/safeAreaInsets";

type ScheduleScreenLayoutProps = {
  children: ReactNode;
};

export function ScheduleScreenLayout({ children }: ScheduleScreenLayoutProps) {
  const insets = useStableSafeAreaInsets();
  const bottomInset = monthViewScreenBottomPadding(insets, BOTTOM_TAB_INSET);

  return (
    <ThemedView
      bottomInset={bottomInset}
      edges={["left", "right"]}
      inset="compact"
      padBottom={false}
      scroll={false}
      surface="default"
      variant="screen"
      style={{ paddingTop: insets.top }}
    >
      {children}
    </ThemedView>
  );
}
