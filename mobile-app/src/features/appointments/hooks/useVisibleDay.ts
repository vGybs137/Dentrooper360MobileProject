import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import type { NativeSyntheticEvent } from "react-native";
import type { PagerViewOnPageSelectedEventData } from "react-native-pager-view";

import { useLatestRef } from "@/shared";

import { usePagerPageState } from "./usePagerPageState";
import { useCalendarSelectionStore } from "../state/calendarSelectionStore";
import {
  buildDayViewWindow,
  coerceDayViewDayKey,
  DAY_PAGER_RADIUS,
  toDayKey,
  todayCalendarDate,
  type DayKey,
} from "../utils/calendar";
import { PAGER_RECENTER_IGNORE_MS } from "../utils/calendar/pagerWindow.constants";
import { shouldIgnoreStalePagerSelection } from "../utils/calendar/shouldIgnoreStalePagerSelection";
import { shouldRecenterPagerWindow } from "../utils/calendar/shouldRecenterPagerWindow";

export type UseVisibleDayResult = {
  days: DayKey[];
  initialIndex: number;
  pageIndex: number;
  visibleDayKey: DayKey;
  /** Changes when the window recenters. Remount PagerView with this key. */
  windowKey: string;
  isDragging: boolean;
  onPageSelected: ReturnType<typeof usePagerPageState>["onPageSelected"];
  onPageScrollStateChanged: ReturnType<
    typeof usePagerPageState
  >["onPageScrollStateChanged"];
  setPageIndex: (index: number) => void;
};

/**
 * Tracks the settled day pager page.
 * Day window skips Sundays and recenters near either edge.
 * A selected day outside the window (after visiting month view) recenters it.
 */
export function useVisibleDay(centerDayKey?: DayKey): UseVisibleDayResult {
  const [center, setCenter] = useState(() =>
    coerceDayViewDayKey(
      centerDayKey ??
        useCalendarSelectionStore.getState().selectedDayKey ??
        toDayKey(todayCalendarDate()),
    ),
  );
  const centerRef = useRef(center);
  const ignoreNonCenterUntilRef = useRef(0);

  const days = useMemo(() => buildDayViewWindow(center, DAY_PAGER_RADIUS), [center]);
  const daysRef = useLatestRef(days);
  useLayoutEffect(() => {
    centerRef.current = center;
  }, [center]);

  const initialIndex = DAY_PAGER_RADIUS;
  const { pageIndex, isDragging, onPageSelected: setSelectedPage, onPageScrollStateChanged, setPageIndex } =
    usePagerPageState(initialIndex);

  const recenterOn = useCallback(
    (dayKey: DayKey) => {
      ignoreNonCenterUntilRef.current = Date.now() + PAGER_RECENTER_IGNORE_MS;
      const coerced = coerceDayViewDayKey(dayKey);
      centerRef.current = coerced;
      setCenter(coerced);
      setPageIndex(DAY_PAGER_RADIUS);
    },
    [setPageIndex],
  );

  useEffect(() => {
    if (!centerDayKey) {
      return;
    }

    const coerced = coerceDayViewDayKey(centerDayKey);
    if (daysRef.current.includes(coerced)) {
      return;
    }

    recenterOn(coerced);
  }, [centerDayKey, daysRef, recenterOn]);

  const onPageSelected = useCallback(
    (event: NativeSyntheticEvent<PagerViewOnPageSelectedEventData>) => {
      const index = event.nativeEvent.position;
      if (
        shouldIgnoreStalePagerSelection(
          index,
          DAY_PAGER_RADIUS,
          Date.now(),
          ignoreNonCenterUntilRef.current,
        )
      ) {
        return;
      }

      const window = daysRef.current;
      const nextCenter = window[index];
      if (
        nextCenter &&
        nextCenter !== centerRef.current &&
        shouldRecenterPagerWindow(index, window.length)
      ) {
        recenterOn(nextCenter);
        return;
      }

      setSelectedPage(event);
    },
    [daysRef, recenterOn, setSelectedPage],
  );

  const visibleDayKey = days[pageIndex] ?? center;

  return {
    days,
    initialIndex,
    pageIndex,
    visibleDayKey,
    windowKey: center,
    isDragging,
    onPageSelected,
    onPageScrollStateChanged,
    setPageIndex,
  };
}
