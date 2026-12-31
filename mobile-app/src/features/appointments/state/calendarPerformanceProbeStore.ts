import { create } from "zustand";

import type {
  CalendarPerformanceCacheSource,
  CalendarPerformancePagerId,
  CalendarPerformancePagerMount,
} from "../utils/calendarPerformance.types";

type CalendarPerformanceProbeState = {
  keepAliveViews: string[];
  pagerMounts: Partial<
    Record<CalendarPerformancePagerId, CalendarPerformancePagerMount>
  >;
  loadedCacheKeys: Partial<Record<CalendarPerformanceCacheSource, number>>;
  jsFrameMaxGapMs: number;
  jsDroppedFrames: number;
  lastSelectedDayKey: string | null;
  lastSelectedDayChangeAtMs: number | null;
  setKeepAliveViews: (views: string[]) => void;
  setPagerMount: (
    pagerId: CalendarPerformancePagerId,
    mount: CalendarPerformancePagerMount,
  ) => void;
  setLoadedCacheKeys: (
    source: CalendarPerformanceCacheSource,
    count: number,
  ) => void;
  recordJsFrameGap: (gapMs: number, dropped: boolean) => void;
  recordSelectedDayChange: (dayKey: string, atMs: number) => void;
  resetJsFrameStats: () => void;
};

export const useCalendarPerformanceProbeStore =
  create<CalendarPerformanceProbeState>((set, get) => ({
    keepAliveViews: [],
    pagerMounts: {},
    loadedCacheKeys: {},
    jsFrameMaxGapMs: 0,
    jsDroppedFrames: 0,
    lastSelectedDayKey: null,
    lastSelectedDayChangeAtMs: null,
    setKeepAliveViews: (views) => set({ keepAliveViews: views }),
    setPagerMount: (pagerId, mount) =>
      set({ pagerMounts: { ...get().pagerMounts, [pagerId]: mount } }),
    setLoadedCacheKeys: (source, count) =>
      set({
        loadedCacheKeys: { ...get().loadedCacheKeys, [source]: count },
      }),
    recordJsFrameGap: (gapMs, dropped) =>
      set({
        jsFrameMaxGapMs: Math.max(get().jsFrameMaxGapMs, gapMs),
        jsDroppedFrames: get().jsDroppedFrames + (dropped ? 1 : 0),
      }),
    recordSelectedDayChange: (dayKey, atMs) =>
      set({
        lastSelectedDayKey: dayKey,
        lastSelectedDayChangeAtMs: atMs,
      }),
    resetJsFrameStats: () => set({ jsFrameMaxGapMs: 0, jsDroppedFrames: 0 }),
  }));
