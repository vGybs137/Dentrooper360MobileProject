import React, {
  forwardRef,
  memo,
  useImperativeHandle,
  useMemo,
  useRef,
  type ComponentRef,
} from "react";
import { View } from "react-native";
import PagerView from "react-native-pager-view";
import { useNativeColors, semantic } from "@/design-system";

import type { MonthAppointmentsCache } from "../../utils/scheduleAppointmentPreview.types";
import { monthEventsSlice } from "../../utils/monthEventsSlice";
import {
  addMonths,
  focusMonthForWeek,
  toMonthKey,
  type DayKey,
} from "../../utils/calendar";

import { MONTH_VIEW_PAGER_RENDER_RADIUS } from "../../constants/schedule.constants";
import { useRecordCalendarPagerMount } from "../../hooks/useRecordCalendarPagerMount";
import { isCalendarPerformanceBaselineEnabled } from "../../utils/isCalendarPerformanceBaselineEnabled";
import type { DayPressCallback, MonthWeekPagerHandle } from "../../types";
import type { DayCellEventIndicators } from "./DayCell";

import { CalendarPerformanceMountedPage } from "../CalendarPerformanceMountedPage";
import { MonthWeekStrip } from "./MonthWeekStrip";

export type { MonthWeekPagerHandle };

export type MonthWeekPagerProps = {
  weeks: DayKey[];
  initialIndex: number;
  pageIndex: number;
  appointmentsCache?: MonthAppointmentsCache;
  eventIndicators?: DayCellEventIndicators;
  scrollEnabled?: boolean;
  onDayPress?: DayPressCallback;
  onPageSelected: MonthWeekPagerOnPageSelected;
  onPageScrollStateChanged?: MonthWeekPagerOnPageScrollStateChanged;
};

type MonthWeekPagerOnPageSelected = NonNullable<
  React.ComponentProps<typeof PagerView>["onPageSelected"]
>;
type MonthWeekPagerOnPageScrollStateChanged = NonNullable<
  React.ComponentProps<typeof PagerView>["onPageScrollStateChanged"]
>;

type PagerViewRef = ComponentRef<typeof PagerView>;

/**
 * Horizontal snapped week pages (sheet-open mode).
 * Only nearby pages mount a real MonthWeekStrip for scroll performance.
 * Each strip receives focus-month (+ neighbor) day maps only.
 */
type MonthWeekPagerPageProps = {
  weekStartKey: DayKey;
  pageIndex: number;
  index: number;
  measurePages: boolean;
  appointmentsCache: MonthAppointmentsCache;
  eventIndicators: DayCellEventIndicators;
  onDayPress?: DayPressCallback;
};

function MonthWeekPagerPage({
  weekStartKey,
  pageIndex,
  index,
  measurePages,
  appointmentsCache,
  eventIndicators,
  onDayPress,
}: MonthWeekPagerPageProps) {
  const shouldRender =
    Math.abs(index - pageIndex) <= MONTH_VIEW_PAGER_RENDER_RADIUS;
  const focusMonth = focusMonthForWeek(weekStartKey);
  const monthKey = toMonthKey(focusMonth);
  const content = (
    <MonthWeekStrip
      weekStartKey={weekStartKey}
      eventsByDay={monthEventsSlice(appointmentsCache, monthKey)}
      prevMonthEventsByDay={monthEventsSlice(
        appointmentsCache,
        toMonthKey(addMonths(focusMonth, -1)),
      )}
      nextMonthEventsByDay={monthEventsSlice(
        appointmentsCache,
        toMonthKey(addMonths(focusMonth, 1)),
      )}
      eventIndicators={eventIndicators}
      onDayPress={onDayPress}
    />
  );

  return (
    <View collapsable={false} className="flex-1">
      {shouldRender ? (
        measurePages ? (
          <CalendarPerformanceMountedPage pagerId="month-week">
            {content}
          </CalendarPerformanceMountedPage>
        ) : (
          content
        )
      ) : (
        <View className="flex-1" />
      )}
    </View>
  );
}

const MonthWeekPagerInner = forwardRef<MonthWeekPagerHandle, MonthWeekPagerProps>(
  function MonthWeekPagerInner(
    {
      weeks,
      initialIndex,
      pageIndex,
      appointmentsCache = {},
      eventIndicators = "dots",
      scrollEnabled = true,
      onDayPress,
      onPageSelected,
      onPageScrollStateChanged,
    },
    ref,
  ) {
    const native = useNativeColors();
    const pagerRef = useRef<PagerViewRef>(null);
    const pageMargin = semantic.space.stack.compact;
    const pagerStyle = useMemo(
      () => ({ flex: 1, backgroundColor: native.surface.default }),
      [native],
    );

    useImperativeHandle(
      ref,
      () => ({
        setPage: (index: number) => {
          pagerRef.current?.setPage(index);
        },
        setPageWithoutAnimation: (index: number) => {
          pagerRef.current?.setPageWithoutAnimation(index);
        },
      }),
      [],
    );
    useRecordCalendarPagerMount("month-week", weeks.length, pageIndex, MONTH_VIEW_PAGER_RENDER_RADIUS);
    const measurePages = isCalendarPerformanceBaselineEnabled();
    const pages = useMemo(
      () =>
        weeks.map((weekStartKey, index) => (
          <MonthWeekPagerPage
            key={weekStartKey}
            weekStartKey={weekStartKey}
            pageIndex={pageIndex}
            index={index}
            measurePages={measurePages}
            appointmentsCache={appointmentsCache}
            eventIndicators={eventIndicators}
            onDayPress={onDayPress}
          />
        )),
      [
        appointmentsCache,
        eventIndicators,
        measurePages,
        onDayPress,
        pageIndex,
        weeks,
      ],
    );

    return (
      <PagerView
        ref={pagerRef}
        style={pagerStyle}
        initialPage={initialIndex}
        scrollEnabled={scrollEnabled}
        offscreenPageLimit={MONTH_VIEW_PAGER_RENDER_RADIUS}
        pageMargin={pageMargin}
        onPageSelected={onPageSelected}
        onPageScrollStateChanged={onPageScrollStateChanged}
      >
        {pages}
      </PagerView>
    );
  },
);

export const MonthWeekPager = memo(MonthWeekPagerInner);
