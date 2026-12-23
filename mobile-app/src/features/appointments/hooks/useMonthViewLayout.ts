import { useMemo } from "react";
import { useWindowDimensions } from "react-native";

import { BOTTOM_TAB_INSET, useStableSafeAreaInsets } from "@/shared";
import { estimateMonthViewLayout } from "../utils/estimateMonthViewLayout";
import type { MonthViewLayout } from "../utils/monthViewLayout.types";

/** Window-token geometry so month cells and chips can paint before onLayout. */
export function useMonthViewLayout(): MonthViewLayout {
  const { height: windowHeight } = useWindowDimensions();
  const { bottom, top } = useStableSafeAreaInsets();

  return useMemo(
    () =>
      estimateMonthViewLayout({
        windowHeight,
        insets: { bottom, top },
        tabBarInset: BOTTOM_TAB_INSET,
      }),
    [bottom, top, windowHeight],
  );
}
