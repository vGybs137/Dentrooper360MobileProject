import { useCallback, useLayoutEffect, useMemo, useRef, useState } from "react";
import type { NativeSyntheticEvent } from "react-native";
import type {
  PageScrollStateChangedNativeEventData,
  PagerViewOnPageSelectedEventData,
} from "react-native-pager-view";
import { runOnJS, useSharedValue } from "react-native-reanimated";

import {
  addMonths,
  sameYearMonth,
  toYearMonth,
  type YearMonth,
} from "../utils/calendar";
import {
  PAGER_RECENTER_IGNORE_MS,
  PAGER_WINDOW_RADIUS,
} from "../utils/calendar/pagerWindow.constants";
import { shouldIgnoreStalePagerSelection } from "../utils/calendar/shouldIgnoreStalePagerSelection";
import { shouldRecenterPagerWindow } from "../utils/calendar/shouldRecenterPagerWindow";

import { useAnimatedPagerScroll } from "./useAnimatedPagerScroll";

/** Months before/after the center month in the pager window. */
const MONTH_PAGER_RADIUS = PAGER_WINDOW_RADIUS;

/** Rounded pager progress → month window index. */
function pageIndexFromScrollProgress(
  position: number,
  offset: number,
): number {
  return Math.round(position + offset);
}

function buildMonthWindow(
  center: YearMonth,
  radius: number = MONTH_PAGER_RADIUS,
): YearMonth[] {
  const months: YearMonth[] = [];
  for (let offset = -radius; offset <= radius; offset++) {
    months.push(addMonths(center, offset));
  }
  return months;
}

export type UseVisibleMonthResult = {
  months: YearMonth[];
  initialIndex: number;
  /** Center page for grid mounting and pager sync. */
  pageIndex: number;
  visibleMonth: YearMonth;
  /** Month label — follows scroll progress, with optional tap-ahead override. */
  headerMonth: YearMonth;
  isDragging: boolean;
  /** UI-thread scroll handler — pass to Animated PagerView. */
  pageScrollHandler: ReturnType<typeof useAnimatedPagerScroll>;
  onPageSelected: (
    event: NativeSyntheticEvent<PagerViewOnPageSelectedEventData>,
  ) => void;
  onPageScrollStateChanged: (
    event: NativeSyntheticEvent<PageScrollStateChangedNativeEventData>,
  ) => void;
  setPageIndex: (index: number) => void;
  /**
   * Jump the header label without remounting pager grids.
   * Used for out-of-month taps while the pager animates to the target page.
   */
  setHeaderPageIndex: (index: number) => void;
  /** Changes when the window recenters. Remount PagerView with this key. */
  windowKey: string;
  /**
   * Jump to `yearMonth`. Recenters the sliding window when that month is
   * outside the current pages. Caller should skip setPage when recentered.
   */
  focusMonth: (yearMonth: YearMonth) => { index: number; recentered: boolean };
};

/**
 * Header index updates eagerly from scroll progress; grid mount index follows
 * immediately so the visible page always has a MonthGrid (see MonthPager memo).
 */
export function useVisibleMonth(
  centerMonth?: YearMonth,
): UseVisibleMonthResult {
  const [center, setCenter] = useState(() => centerMonth ?? toYearMonth(new Date()));
  const centerRef = useRef(center);
  const ignoreNonCenterUntilRef = useRef(0);

  const months = useMemo(() => buildMonthWindow(center, MONTH_PAGER_RADIUS), [center]);
  const monthsRef = useRef(months);
  useLayoutEffect(() => {
    centerRef.current = center;
    monthsRef.current = months;
  }, [center, months]);

  const initialIndex = MONTH_PAGER_RADIUS;
  const [headerPageIndex, setHeaderPageIndexState] = useState(initialIndex);
  const [mountPageIndex, setMountPageIndexState] = useState(initialIndex);
  const [headerOverrideIndex, setHeaderOverrideIndex] = useState<number | null>(null);
  const [isDragging, setIsDragging] = useState(false);

  const headerPageIndexRef = useRef(initialIndex);
  const mountPageIndexRef = useRef(initialIndex);
  const headerOverrideIndexRef = useRef<number | null>(null);
  const lastScrollEventIdRef = useRef(0);
  const scrollStateRef = useRef<"idle" | "dragging" | "settling">("idle");
  const scrollEventId = useSharedValue(0);

  const headerPageIndexEffective = headerOverrideIndex ?? headerPageIndex;
  const headerMonth = months[headerPageIndexEffective] ?? center;
  const visibleMonth = months[headerPageIndex] ?? center;

  const clearHeaderOverride = useCallback(() => {
    headerOverrideIndexRef.current = null;
    setHeaderOverrideIndex(null);
  }, []);

  const setPageIndex = useCallback(
    (next: number) => {
      clearHeaderOverride();
      const nextEventId = scrollEventId.get() + 1;
      scrollEventId.set(nextEventId);
      lastScrollEventIdRef.current = nextEventId;
      headerPageIndexRef.current = next;
      mountPageIndexRef.current = next;
      setHeaderPageIndexState(next);
      setMountPageIndexState(next);
    },
    [clearHeaderOverride, scrollEventId],
  );

  const applyHeaderFromScroll = useCallback(
    (position: number, offset: number) => {
      const index = pageIndexFromScrollProgress(position, offset);
      if (headerPageIndexRef.current !== index) {
        headerPageIndexRef.current = index;
        setHeaderPageIndexState(index);
      }

      const override = headerOverrideIndexRef.current;
      if (override != null && index === override) {
        clearHeaderOverride();
      }
    },
    [clearHeaderOverride],
  );

  const applyMountFromScroll = useCallback((position: number, offset: number) => {
    const index = pageIndexFromScrollProgress(position, offset);
    if (mountPageIndexRef.current !== index) {
      mountPageIndexRef.current = index;
      setMountPageIndexState(index);
    }
  }, []);

  const setHeaderPageIndex = useCallback((next: number) => {
    headerOverrideIndexRef.current = next;
    setHeaderOverrideIndex(next);
  }, []);

  const syncScrollProgress = useCallback(
    (position: number, offset: number, eventId: number) => {
      if (Date.now() < ignoreNonCenterUntilRef.current) return;

      if (eventId <= lastScrollEventIdRef.current) return;

      const index = pageIndexFromScrollProgress(position, offset);
      const pagerInMotion =
        scrollStateRef.current !== "idle" ||
        offset !== 0 ||
        index !== mountPageIndexRef.current;

      // Drop stale callbacks after settle; still accept the first frames of a
      // new swipe before pageScrollState reaches "dragging".
      if (!pagerInMotion) return;

      lastScrollEventIdRef.current = eventId;
      applyHeaderFromScroll(position, offset);
      applyMountFromScroll(position, offset);
    },
    [applyHeaderFromScroll, applyMountFromScroll],
  );

  const pageScrollHandler = useAnimatedPagerScroll(
    {
      onPageScroll: (event) => {
        "worklet";
        const nextEventId = scrollEventId.get() + 1;
        scrollEventId.set(nextEventId);
        runOnJS(syncScrollProgress)(event.position, event.offset, nextEventId);
      },
    },
    [scrollEventId, syncScrollProgress],
  );

  const recenterOn = useCallback(
    (yearMonth: YearMonth) => {
      ignoreNonCenterUntilRef.current = Date.now() + PAGER_RECENTER_IGNORE_MS;
      centerRef.current = yearMonth;
      setCenter(yearMonth);
      setPageIndex(MONTH_PAGER_RADIUS);
    },
    [setPageIndex],
  );

  const focusMonth = useCallback(
    (yearMonth: YearMonth) => {
      const index = monthsRef.current.findIndex((month) =>
        sameYearMonth(month, yearMonth),
      );
      if (index >= 0) {
        return { index, recentered: false };
      }

      recenterOn(yearMonth);
      return { index: MONTH_PAGER_RADIUS, recentered: true };
    },
    [recenterOn],
  );

  const onPageSelected = useCallback(
    (event: NativeSyntheticEvent<PagerViewOnPageSelectedEventData>) => {
      const index = event.nativeEvent.position;
      if (
        shouldIgnoreStalePagerSelection(
          index,
          MONTH_PAGER_RADIUS,
          Date.now(),
          ignoreNonCenterUntilRef.current,
        )
      ) {
        return;
      }

      const window = monthsRef.current;
      const nextCenter = window[index];
      if (
        nextCenter &&
        !sameYearMonth(nextCenter, centerRef.current) &&
        shouldRecenterPagerWindow(index, window.length)
      ) {
        recenterOn(nextCenter);
        return;
      }

      setPageIndex(index);
    },
    [recenterOn, setPageIndex],
  );

  const onPageScrollStateChanged = useCallback(
    (event: NativeSyntheticEvent<PageScrollStateChangedNativeEventData>) => {
      const nextState = event.nativeEvent.pageScrollState;
      scrollStateRef.current = nextState;
      setIsDragging(nextState !== "idle");

      if (nextState === "dragging") {
        clearHeaderOverride();
      }

      if (nextState === "idle") {
        clearHeaderOverride();
      }
    },
    [clearHeaderOverride],
  );

  return {
    months,
    initialIndex,
    pageIndex: mountPageIndex,
    visibleMonth,
    headerMonth,
    isDragging,
    pageScrollHandler,
    onPageSelected,
    onPageScrollStateChanged,
    setPageIndex,
    setHeaderPageIndex,
    windowKey: `${center.year}-${center.month}`,
    focusMonth,
  };
}
