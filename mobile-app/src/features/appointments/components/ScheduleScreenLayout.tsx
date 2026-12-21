import type { ReactNode } from "react";

import { ThemedView } from "@/design-system";
import { BOTTOM_TAB_INSET, useStableSafeAreaInsets } from "@/shared";
import { monthViewScreenBottomPadding } from "../utils/monthViewScreenBottomPadding";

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
