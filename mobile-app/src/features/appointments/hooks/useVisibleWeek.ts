import { useCallback, useLayoutEffect, useMemo, useRef, useState } from "react";
import type { NativeSyntheticEvent } from "react-native";
import type { PagerViewOnPageSelectedEventData } from "react-native-pager-view";

import { useLatestRef } from "@/shared";

import { usePagerPageState } from "./usePagerPageState";
import {
  buildWeekWindow,
  toDayKey,
  todayCalendarDate,
  WEEK_PAGER_RADIUS,
  weekStartDayKey,
  type DayKey,
  type WeekdayIndex,
} from "../utils/calendar";
import { PAGER_RECENTER_IGNORE_MS } from "../utils/calendar/pagerWindow.constants";
import { shouldIgnoreStalePagerSelection } from "../utils/calendar/shouldIgnoreStalePagerSelection";
import { shouldRecenterPagerWindow } from "../utils/calendar/shouldRecenterPagerWindow";

export type PagerFocusResult = {
  index: number;
  recentered: boolean;
};

export type UseVisibleWeekResult = {
  weeks: DayKey[];
  initialIndex: number;
  pageIndex: number;
  visibleWeekStart: DayKey;
  /** Changes when the window recenters. Remount PagerView with this key. */
  windowKey: string;
  isDragging: boolean;
  onPageSelected: ReturnType<typeof usePagerPageState>["onPageSelected"];
  onPageScrollStateChanged: ReturnType<
    typeof usePagerPageState
  >["onPageScrollStateChanged"];
  setPageIndex: (index: number) => void;
  /**
   * Move the pager to `weekStart`. Recenters the sliding window when the week
   * is outside the current pages.
   */
  focusWeek: (weekStart: DayKey) => PagerFocusResult;
};

/**
 * Tracks the settled week pager page.
 * The window recenters near either edge so swipe range stays unbounded
 * without mounting hundreds of pages.
 */
export function useVisibleWeek(
  weekStartsOn: WeekdayIndex = 0,
  centerDayKey?: DayKey,
): UseVisibleWeekResult {
  const [center, setCenter] = useState(() =>
    weekStartDayKey(
      centerDayKey ?? toDayKey(todayCalendarDate()),
      weekStartsOn,
    ),
  );
  const centerRef = useRef(center);
  const ignoreNonCenterUntilRef = useRef(0);

  const weeks = useMemo(() => buildWeekWindow(center, WEEK_PAGER_RADIUS), [center]);
  const weeksRef = useLatestRef(weeks);
  useLayoutEffect(() => {
    centerRef.current = center;
  }, [center]);

  const initialIndex = WEEK_PAGER_RADIUS;
  const { pageIndex, isDragging, onPageSelected: setSelectedPage, onPageScrollStateChanged, setPageIndex } =
    usePagerPageState(initialIndex);

  const beginRecenter = useCallback(() => {
    ignoreNonCenterUntilRef.current = Date.now() + PAGER_RECENTER_IGNORE_MS;
  }, []);

  const recenterOn = useCallback(
    (weekStart: DayKey) => {
      beginRecenter();
      centerRef.current = weekStart;
      setCenter(weekStart);
      setPageIndex(WEEK_PAGER_RADIUS);
    },
    [beginRecenter, setPageIndex],
  );

  const focusWeek = useCallback(
    (weekStart: DayKey): PagerFocusResult => {
      const index = weeksRef.current.indexOf(weekStart);
      if (index >= 0) {
        return { index, recentered: false };
      }

      recenterOn(weekStart);
      return { index: WEEK_PAGER_RADIUS, recentered: true };
    },
    [recenterOn, weeksRef],
  );

  const onPageSelected = useCallback(
    (event: NativeSyntheticEvent<PagerViewOnPageSelectedEventData>) => {
      const index = event.nativeEvent.position;
      if (
        shouldIgnoreStalePagerSelection(
          index,
          WEEK_PAGER_RADIUS,
          Date.now(),
          ignoreNonCenterUntilRef.current,
        )
      ) {
        return;
      }

      const window = weeksRef.current;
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
    [recenterOn, setSelectedPage, weeksRef],
  );

  const visibleWeekStart = weeks[pageIndex] ?? center;

  return {
    weeks,
    initialIndex,
    pageIndex,
    visibleWeekStart,
    windowKey: center,
    isDragging,
    onPageSelected,
    onPageScrollStateChanged,
    setPageIndex,
    focusWeek,
  };
}
