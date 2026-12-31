import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { View, type LayoutChangeEvent } from "react-native";

import { useLatestRef } from "@/shared";

import { DayEventsSheet } from "../day-events-sheet";
import { WEEK_VIEW_GUTTER_WIDTH } from "../../constants/schedule.constants";
import { WeekHighlightDayContext } from "../../state/WeekHighlightDayContext";
import { useDayEventsSheetProgress } from "../../hooks/useDayEventsSheetProgress";
import { useRecordCalendarCacheKeys } from "../../hooks/useRecordCalendarCacheKeys";
import { useWeekAppointmentsCache } from "../../hooks/useWeekAppointmentsCache";
import { useVisibleWeek } from "../../hooks/useVisibleWeek";
import {
  selectCalendarDay,
  useCalendarSelectionStore,
} from "../../state/calendarSelectionStore";
import type { DayEventsSheetHandle } from "../../types";
import {
  addDays,
  parseDayKey,
  toDayKey,
  weekdayOffset,
  type DayKey,
  type WeekdayIndex,
} from "../../utils/calendar";

import { WeekCalendarHeader } from "./WeekCalendarHeader";
import { WeekCalendarPager } from "./WeekCalendarPager";

export type WeekCalendarProps = {
  weekStartsOn?: WeekdayIndex;
};

/** Week view shell — header, day row, timed grids, and day-events sheet. */
export function WeekCalendar({ weekStartsOn = 0 }: WeekCalendarProps) {
  const {
    weeks,
    initialIndex,
    pageIndex,
    visibleWeekStart,
    isDragging,
    onPageSelected: onPageSelectedBase,
    onPageScrollStateChanged,
    windowKey,
  } = useVisibleWeek(weekStartsOn);

  const { ensureVisibleWindow, getEventsForWeek, getEventsForDay, loadedWeekStartKeys } =
    useWeekAppointmentsCache({
      isDragging,
    });

  const selectedDayKey = useCalendarSelectionStore((s) => s.selectedDayKey);
  /** Header highlight — cleared when the sheet closes so no day stays selected. */
  const [highlightDayKey, setHighlightDayKey] = useState<DayKey | null>(null);
  const sheetDayKey = highlightDayKey ?? selectedDayKey;
  const events = getEventsForDay(sheetDayKey);

  const [sheetOpen, setSheetOpen] = useState(false);
  const [hostHeight, setHostHeight] = useState(0);
  const [chromeHeight, setChromeHeight] = useState(0);
  const [dayHeaderHeight, setDayHeaderHeight] = useState(0);

  const sheetRef = useRef<DayEventsSheetHandle>(null);
  const latestRef = useLatestRef({ isDragging, selectedDayKey, highlightDayKey, pageIndex });
  const sheetOpenRef = useRef(sheetOpen);
  useLayoutEffect(() => {
    sheetOpenRef.current = sheetOpen;
  }, [sheetOpen]);

  const sheetSnapHeight = useMemo(() => {
    if (hostHeight <= 0 || dayHeaderHeight <= 0) return 0;
    return Math.max(0, Math.round(hostHeight - chromeHeight - dayHeaderHeight));
  }, [chromeHeight, dayHeaderHeight, hostHeight]);

  const handleSettledOpen = useCallback(() => {
    setSheetOpen(true);
    sheetOpenRef.current = true;
    setHighlightDayKey((prev) => prev ?? latestRef.current.selectedDayKey);
  }, [latestRef]);

  const handleSettledClosed = useCallback(() => {
    setSheetOpen(false);
    sheetOpenRef.current = false;
    setHighlightDayKey(null);
  }, []);

  const handleMotionStart = useCallback(() => {}, []);

  const {
    setSnapHeight,
    sheetAnimatedStyle,
    sheetAnimatedProps,
    beginDrag,
    applyDragTranslation,
    endDrag,
    open: openSheet,
    close: closeSheet,
  } = useDayEventsSheetProgress({
    onSettledOpen: handleSettledOpen,
    onSettledClosed: handleSettledClosed,
    onMotionStart: handleMotionStart,
  });

  // Keep shared snap height in sync before the next press can open the sheet.
  useEffect(() => {
    setSnapHeight(sheetSnapHeight);
  }, [setSnapHeight, sheetSnapHeight]);

  useEffect(() => {
    ensureVisibleWindow(visibleWeekStart);
  }, [ensureVisibleWindow, visibleWeekStart]);

  useRecordCalendarCacheKeys("week", loadedWeekStartKeys.length); const weekEndKey = useMemo(
    () => toDayKey(addDays(parseDayKey(visibleWeekStart), 6)),
    [visibleWeekStart],
  );

  const settleSheetOpen = useCallback(() => {
    if (latestRef.current.isDragging || sheetOpenRef.current || sheetSnapHeight <= 0) return;
    sheetOpenRef.current = true;
    setHighlightDayKey((prev) => prev ?? latestRef.current.selectedDayKey);
    setSnapHeight(sheetSnapHeight);
    openSheet();
  }, [latestRef, openSheet, setSnapHeight, sheetSnapHeight]);

  const handleDayPress = useCallback(
    (dayKey: DayKey, _alreadySelected: boolean) => {
      setHighlightDayKey(dayKey);
      settleSheetOpen();
    },
    [settleSheetOpen],
  );

  const handlePageSelected = useCallback(
    (event: Parameters<typeof onPageSelectedBase>[0]) => {
      const nextIndex = event.nativeEvent.position;
      const prevIndex = latestRef.current.pageIndex;
      onPageSelectedBase(event);

      if (!sheetOpenRef.current || nextIndex === prevIndex) return;

      const anchor = latestRef.current.highlightDayKey ?? latestRef.current.selectedDayKey;
      const column = weekdayOffset(parseDayKey(anchor), weekStartsOn);
      const nextWeekStart = weeks[nextIndex];
      if (!nextWeekStart) return;

      const nextDayKey = toDayKey(addDays(parseDayKey(nextWeekStart), column));
      setHighlightDayKey(nextDayKey);
      selectCalendarDay(nextDayKey);
    },
    [latestRef, onPageSelectedBase, weekStartsOn, weeks],
  );

  const onHostLayout = useCallback((event: LayoutChangeEvent) => {
    setHostHeight(event.nativeEvent.layout.height);
  }, []);

  const onChromeLayout = useCallback((event: LayoutChangeEvent) => {
    setChromeHeight(event.nativeEvent.layout.height);
  }, []);

  const onDayHeaderLayout = useCallback((event: LayoutChangeEvent) => {
    const next = event.nativeEvent.layout.height;
    setDayHeaderHeight((prev) => (prev === next ? prev : next));
  }, []);

  return (
    <WeekHighlightDayContext.Provider value={highlightDayKey}>
      <View
        onLayout={onHostLayout}
        style={{ flex: 1, width: "100%", alignSelf: "stretch" }}
      >
        <View onLayout={onChromeLayout}>
          <WeekCalendarHeader
            weekStartKey={visibleWeekStart}
            weekEndKey={weekEndKey}
          />
        </View>

        <View style={{ flex: 1, overflow: "hidden" }}>
          <WeekCalendarPager
            key={windowKey}
            weeks={weeks}
            initialIndex={initialIndex}
            pageIndex={pageIndex}
            weekStartsOn={weekStartsOn}
            gutterWidth={WEEK_VIEW_GUTTER_WIDTH}
            getEventsForWeek={getEventsForWeek}
            onPageSelected={handlePageSelected}
            onPageScrollStateChanged={onPageScrollStateChanged}
            onDayPress={handleDayPress}
            onDayHeaderLayout={onDayHeaderLayout}
            sheetOpen={sheetOpen}
          />

          <DayEventsSheet
            ref={sheetRef}
            dayKey={sheetDayKey}
            events={events}
            snapHeight={sheetSnapHeight}
            sheetAnimatedStyle={sheetAnimatedStyle}
            sheetAnimatedProps={sheetAnimatedProps}
            beginDrag={beginDrag}
            applyDragTranslation={applyDragTranslation}
            endDrag={endDrag}
            open={openSheet}
            close={closeSheet}
          />
        </View>
      </View>
    </WeekHighlightDayContext.Provider>
  );
}
