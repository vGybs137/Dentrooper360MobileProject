import { View } from "react-native";
import { GestureDetector } from "react-native-gesture-handler";
import Animated from "react-native-reanimated";
import { useNativeColors } from "@/design-system";

import { DayEventsSheet } from "../day-events-sheet";
import { SheetOpenProgressContext } from "../../state/SheetOpenProgressContext";
import { useMonthCalendarSession } from "../../hooks/useMonthCalendarSession";
import { useRecordCalendarCacheKeys } from "../../hooks/useRecordCalendarCacheKeys";
import { useMonthSheetGeometry } from "../../hooks/useMonthSheetGeometry";
import type { WeekdayIndex } from "../../utils/calendar";

import { MonthCalendarHeader } from "./MonthCalendarHeader";
import { MonthPager } from "./MonthPager";
import { MonthQuickAddField } from "./MonthQuickAddField";
import { WeekdayHeader } from "./WeekdayHeader";
import { MonthWeekPager } from "./MonthWeekPager";

export type MonthCalendarProps = {
  weekStartsOn?: WeekdayIndex;
};

/** Full-screen month calendar with horizontal paging and day-events sheet. */
export function MonthCalendar({ weekStartsOn = 0 }: MonthCalendarProps) {
  const native = useNativeColors();
  const {
    months, monthWindowKey, initialIndex, pageIndex, visibleMonth, headerMonth,
    pageScrollHandler, onPageSelected, onPageScrollStateChanged, weeks, weekWindowKey,
    weekInitialIndex, weekPageIndex, onWeekPageScrollStateChanged, cache, monthPagerCache,
    selectedDayKey, events, sheetOpen, pagerRef, weekPagerRef, openProgress, setSnapHeight,
    sheetAnimatedStyle, sheetAnimatedProps, beginDrag, applyDragTranslation, endDrag,
    openSheet, closeSheet, handleDayPress, handleWeekDayPress, handleWeekPageSelected,
    monthEventIndicators, openSwipeGesture,
  } = useMonthCalendarSession({ weekStartsOn });
  const geometry = useMonthSheetGeometry({ openProgress, setSnapHeight, visibleMonth, weekStartsOn, selectedDayKey });
  useRecordCalendarCacheKeys("month", Object.keys(cache).length); return (
    <SheetOpenProgressContext.Provider value={openProgress}>
      <View className="w-full flex-1 self-stretch">
        {/* Clip the closed sheet so its chrome can't paint under Quick Add / tabs. */}
        <View
          className="w-full flex-1 overflow-hidden"
          onLayout={geometry.onHostLayout}
        >
          <View onLayout={geometry.onChromeLayout}>
            <MonthCalendarHeader yearMonth={headerMonth} />
            <WeekdayHeader weekStartsOn={weekStartsOn} />
          </View>

          <View
            className="flex-1 overflow-hidden"
            onLayout={geometry.onPagerSlotLayout}
          >
            <GestureDetector gesture={openSwipeGesture}>
              <Animated.View style={geometry.weekClipStyle}>
                <Animated.View
                  animatedProps={geometry.monthTouchProps}
                  style={[
                    geometry.weekPinStyle,
                    geometry.monthPagerVisibilityStyle,
                  ]}
                >
                  <MonthPager
                    key={monthWindowKey}
                    ref={pagerRef}
                    months={months}
                    initialIndex={initialIndex}
                    pageIndex={pageIndex}
                    weekStartsOn={weekStartsOn}
                    appointmentsCache={monthPagerCache}
                    eventIndicators={monthEventIndicators}
                    scrollEnabled={!sheetOpen}
                    onDayPress={handleDayPress}
                    pageScrollHandler={pageScrollHandler}
                    onPageSelected={onPageSelected}
                    onPageScrollStateChanged={onPageScrollStateChanged}
                  />
                </Animated.View>

                <Animated.View
                  collapsable={false}
                  animatedProps={geometry.weekTouchProps}
                  style={[
                    geometry.weekOverlayStyle,
                    { backgroundColor: native.surface.default },
                    geometry.weekPagerVisibilityStyle,
                  ]}
                >
                  <MonthWeekPager
                    key={weekWindowKey}
                    ref={weekPagerRef}
                    weeks={weeks}
                    initialIndex={weekInitialIndex}
                    pageIndex={weekPageIndex}
                    appointmentsCache={cache}
                    eventIndicators="dots"
                    scrollEnabled={sheetOpen}
                    onDayPress={handleWeekDayPress}
                    onPageSelected={handleWeekPageSelected}
                    onPageScrollStateChanged={onWeekPageScrollStateChanged}
                  />
                </Animated.View>
              </Animated.View>
            </GestureDetector>

            <DayEventsSheet
              dayKey={selectedDayKey}
              events={events}
              snapHeight={geometry.sheetSnapHeight}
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

        <MonthQuickAddField dayKey={selectedDayKey} events={events} />
      </View>
    </SheetOpenProgressContext.Provider>
  );
}
