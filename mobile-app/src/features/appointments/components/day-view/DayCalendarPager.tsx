import { memo, useCallback, useMemo } from "react";
import { View } from "react-native";
import PagerView from "react-native-pager-view";
import { semantic } from "@/design-system";

import { DAY_VIEW_PAGER_RENDER_RADIUS } from "../../constants/schedule.constants";
import { useWeekViewAxisLock } from "../../hooks/useWeekViewAxisLock";
import { useRecordCalendarPagerMount } from "../../hooks/useRecordCalendarPagerMount";
import { useAddAppointmentStore } from "../../state/addAppointmentStore";
import { isCalendarPerformanceBaselineEnabled } from "../../utils/isCalendarPerformanceBaselineEnabled";
import type { MonthDayEventPreview } from "../../types";
import type { DayKey } from "../../utils/calendar";

import { CalendarPerformanceMountedPage } from "../CalendarPerformanceMountedPage";
import { DayPageHeaderRow } from "./DayPageHeaderRow";
import { DayTimeGrid } from "./DayTimeGrid";

export type DayCalendarPagerProps = {
  days: DayKey[];
  initialIndex: number;
  pageIndex: number;
  gutterWidth: number;
  getEventsForDay: (dayKey: DayKey) => MonthDayEventPreview[];
  onPageSelected: NonNullable<
    React.ComponentProps<typeof PagerView>["onPageSelected"]
  >;
  onPageScrollStateChanged?: NonNullable<
    React.ComponentProps<typeof PagerView>["onPageScrollStateChanged"]
  >;
};

type DayCalendarPagerPageProps = {
  dayKey: DayKey;
  shouldRender: boolean;
  measurePages: boolean;
  gutterWidth: number;
  events: MonthDayEventPreview[];
  gridTouchHandlers: ReturnType<typeof useWeekViewAxisLock>["gridTouchHandlers"];
  lockPagerForVerticalScroll: () => void;
  resetAxisLock: () => void;
};

function DayCalendarPagerPage({
  dayKey,
  shouldRender,
  measurePages,
  gutterWidth,
  events,
  gridTouchHandlers,
  lockPagerForVerticalScroll,
  resetAxisLock,
}: DayCalendarPagerPageProps) {
  const content = (
    <>
      <DayPageHeaderRow dayKey={dayKey} gutterWidth={gutterWidth} />
      <View className="flex-1" {...gridTouchHandlers}>
        <DayTimeGrid
          dayKey={dayKey}
          events={events}
          gutterWidth={gutterWidth}
          onVerticalScrollBegin={lockPagerForVerticalScroll}
          onVerticalScrollEnd={resetAxisLock}
        />
      </View>
    </>
  );

  return (
    <View collapsable={false} className="flex-1">
      {shouldRender ? (
        measurePages ? (
          <CalendarPerformanceMountedPage pagerId="day">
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

function DayCalendarPagerComponent({
  days,
  initialIndex,
  pageIndex,
  gutterWidth,
  getEventsForDay,
  onPageSelected,
  onPageScrollStateChanged,
}: DayCalendarPagerProps) {
  const pageMargin = semantic.space.stack.compact;
  const {
    pagerScrollEnabled,
    gridTouchHandlers,
    lockPagerForVerticalScroll,
    resetAxisLock,
  } = useWeekViewAxisLock();
  const clearOrCloseAddAppointment = useAddAppointmentStore(
    (state) => state.clearOrClose,
  );

  const handlePageSelected = useCallback<
    NonNullable<React.ComponentProps<typeof PagerView>["onPageSelected"]>
  >(
    (event) => {
      clearOrCloseAddAppointment();
      onPageSelected(event);
    },
    [clearOrCloseAddAppointment, onPageSelected],
  );

  useRecordCalendarPagerMount("day", days.length, pageIndex, DAY_VIEW_PAGER_RENDER_RADIUS);
  const measurePages = isCalendarPerformanceBaselineEnabled();
  const pages = useMemo(
    () =>
      days.map((dayKey, index) => (
        <DayCalendarPagerPage
          key={dayKey}
          dayKey={dayKey}
          shouldRender={
            Math.abs(index - pageIndex) <= DAY_VIEW_PAGER_RENDER_RADIUS
          }
          measurePages={measurePages}
          gutterWidth={gutterWidth}
          events={getEventsForDay(dayKey)}
          gridTouchHandlers={gridTouchHandlers}
          lockPagerForVerticalScroll={lockPagerForVerticalScroll}
          resetAxisLock={resetAxisLock}
        />
      )),
    [
      days,
      getEventsForDay,
      gridTouchHandlers,
      gutterWidth,
      lockPagerForVerticalScroll,
      measurePages,
      pageIndex,
      resetAxisLock,
    ],
  );

  return (
    <PagerView
      style={{ flex: 1 }}
      initialPage={initialIndex}
      scrollEnabled={pagerScrollEnabled}
      offscreenPageLimit={DAY_VIEW_PAGER_RENDER_RADIUS}
      pageMargin={pageMargin}
      onPageSelected={handlePageSelected}
      onPageScrollStateChanged={onPageScrollStateChanged}
    >
      {pages}
    </PagerView>
  );
}

export const DayCalendarPager = memo(DayCalendarPagerComponent);
