import { memo, useLayoutEffect, useState, type ReactNode } from "react";
import { StyleSheet, View } from "react-native";

import { CalendarPerformanceOverlay } from "../components/CalendarPerformanceOverlay";
import { DayCalendar } from "../components/day-view";
import { MonthCalendar } from "../components/month-view";
import { ScheduleScreenLayout } from "../components/ScheduleScreenLayout";
import { WeekCalendar } from "../components/week-view";
import { useRecordCalendarKeepAlive } from "../hooks/useRecordCalendarKeepAlive";
import { isCalendarPerformanceBaselineEnabled } from "../utils/isCalendarPerformanceBaselineEnabled";
import {
  useSchedulePreferencesHasHydrated,
  useSchedulePreferencesStore,
  useWeekStartsOn,
} from "../state/schedulePreferencesStore";
import {
  applyScheduleViewPreference,
  useScheduleViewModeStore,
  type ScheduleViewMode,
} from "../state/scheduleViewModeStore";

type CalendarLayerProps = {
  mode: ScheduleViewMode;
  activeMode: ScheduleViewMode;
  children: ReactNode;
};

type MountedViews = Record<ScheduleViewMode, boolean>;

function mountedFor(active: ScheduleViewMode): MountedViews {
  return {
    month: active === "month",
    week: active === "week",
    day: active === "day",
  };
}

function rememberMode(
  prev: MountedViews,
  mode: ScheduleViewMode,
): MountedViews {
  if (prev[mode]) return prev;
  return { ...prev, [mode]: true };
}

function CalendarLayer({ mode, activeMode, children }: CalendarLayerProps) {
  const visible = mode === activeMode;

  return (
    <View
      pointerEvents={visible ? "auto" : "none"}
      style={[
        StyleSheet.absoluteFill,
        { opacity: visible ? 1 : 0, zIndex: visible ? 1 : 0 },
      ]}
    >
      {children}
    </View>
  );
}

function ScheduleCalendarViewsComponent() {
  if (useSchedulePreferencesStore.getState().hasHydrated) {
    applyScheduleViewPreference();
  }

  const viewMode = useScheduleViewModeStore((state) => state.viewMode);
  const weekStartsOn = useWeekStartsOn();
  const preferencesHydrated = useSchedulePreferencesHasHydrated();
  const [mounted, setMounted] = useState<MountedViews>(() =>
    mountedFor(useScheduleViewModeStore.getState().viewMode),
  );
  if (!mounted[viewMode]) {
    setMounted((prev) => rememberMode(prev, viewMode));
  }

  useLayoutEffect(() => {
    if (!preferencesHydrated) {
      return;
    }
    applyScheduleViewPreference();
  }, [preferencesHydrated]);

  useRecordCalendarKeepAlive(mounted);

  return (
    <ScheduleScreenLayout>
      <View style={styles.host}>
        {mounted.month ? (
          <CalendarLayer activeMode={viewMode} mode="month">
            <MonthCalendar weekStartsOn={weekStartsOn} />
          </CalendarLayer>
        ) : null}
        {mounted.week ? (
          <CalendarLayer activeMode={viewMode} mode="week">
            <WeekCalendar weekStartsOn={weekStartsOn} />
          </CalendarLayer>
        ) : null}
        {mounted.day ? (
          <CalendarLayer activeMode={viewMode} mode="day">
            <DayCalendar weekStartsOn={weekStartsOn} />
          </CalendarLayer>
        ) : null}
        {isCalendarPerformanceBaselineEnabled() ? (
          <CalendarPerformanceOverlay viewMode={viewMode} />
        ) : null}
      </View>
    </ScheduleScreenLayout>
  );
}

const styles = StyleSheet.create({
  host: {
    flex: 1,
  },
});

export const ScheduleCalendarViews = memo(ScheduleCalendarViewsComponent);
