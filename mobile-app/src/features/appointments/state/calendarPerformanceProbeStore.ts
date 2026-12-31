import { create } from "zustand";

import { publishCalendarPerformancePagerMounts } from "../utils/publishCalendarPerformancePagerMounts";
import type {
  CalendarPerformanceCacheSource,
  CalendarPerformancePagerId,
  CalendarPerformancePagerMount,
} from "../utils/calendarPerformance.types";

type CalendarPerformanceProbeState = {
  measurementActive: boolean;
  overlayVisible: boolean;
  isolatedClinicConfirmed: boolean;
  keepAliveViews: string[];
  pagerMounts: Partial<
    Record<CalendarPerformancePagerId, CalendarPerformancePagerMount>
  >;
  loadedCacheKeys: Partial<Record<CalendarPerformanceCacheSource, number>>;
  activeAppointmentSubscriptions: number;
  jsFrameMaxGapMs: number;
  jsDroppedFrames: number;
  lastSelectedDayKey: string | null;
  lastSelectedDayChangeAtMs: number | null;
  setMeasurementActive: (active: boolean) => void;
  setOverlayVisible: (visible: boolean) => void;
  setIsolatedClinicConfirmed: (confirmed: boolean) => void;
  setKeepAliveViews: (views: string[]) => void;
  setPagerMount: (
    pagerId: CalendarPerformancePagerId,
    mount: CalendarPerformancePagerMount,
  ) => void;
  clearPagerMount: (pagerId: CalendarPerformancePagerId) => void;
  setLoadedCacheKeys: (
    source: CalendarPerformanceCacheSource,
    count: number,
  ) => void;
  clearLoadedCacheKeys: (source: CalendarPerformanceCacheSource) => void;
  publishProbeStats: (stats: {
    jsFrameMaxGapMs: number;
    jsDroppedFrames: number;
    activeAppointmentSubscriptions: number;
    actualMountedPages: Partial<Record<CalendarPerformancePagerId, number>>;
  }) => void;
  recordSelectedDayChange: (dayKey: string, atMs: number) => void;
  resetJsFrameStats: () => void;
};

const initialProbeState = {
  measurementActive: false,
  overlayVisible: false,
  isolatedClinicConfirmed: false,
  keepAliveViews: [] as string[],
  pagerMounts: {} as CalendarPerformanceProbeState["pagerMounts"],
  loadedCacheKeys: {} as CalendarPerformanceProbeState["loadedCacheKeys"],
  activeAppointmentSubscriptions: 0,
  jsFrameMaxGapMs: 0,
  jsDroppedFrames: 0,
  lastSelectedDayKey: null as string | null,
  lastSelectedDayChangeAtMs: null as number | null,
};

export const useCalendarPerformanceProbeStore =
  create<CalendarPerformanceProbeState>((set, get) => ({
    ...initialProbeState,
    setMeasurementActive: (measurementActive) => set({ measurementActive }),
    setOverlayVisible: (overlayVisible) => set({ overlayVisible }),
    setIsolatedClinicConfirmed: (isolatedClinicConfirmed) =>
      set({ isolatedClinicConfirmed }),
    setKeepAliveViews: (views) => set({ keepAliveViews: views }),
    setPagerMount: (pagerId, mount) =>
      set({ pagerMounts: { ...get().pagerMounts, [pagerId]: mount } }),
    clearPagerMount: (pagerId) => {
      const pagerMounts = { ...get().pagerMounts };
      delete pagerMounts[pagerId];
      set({ pagerMounts });
    },
    setLoadedCacheKeys: (source, count) =>
      set({
        loadedCacheKeys: { ...get().loadedCacheKeys, [source]: count },
      }),
    clearLoadedCacheKeys: (source) => {
      const loadedCacheKeys = { ...get().loadedCacheKeys };
      delete loadedCacheKeys[source];
      set({ loadedCacheKeys });
    },
    publishProbeStats: ({
      jsFrameMaxGapMs,
      jsDroppedFrames,
      activeAppointmentSubscriptions,
      actualMountedPages,
    }) => {
      set({
        jsFrameMaxGapMs,
        jsDroppedFrames,
        activeAppointmentSubscriptions,
        pagerMounts: publishCalendarPerformancePagerMounts(
          get().pagerMounts,
          actualMountedPages,
        ),
      });
    },
    recordSelectedDayChange: (dayKey, atMs) =>
      set({
        lastSelectedDayKey: dayKey,
        lastSelectedDayChangeAtMs: atMs,
      }),
    resetJsFrameStats: () => set({ jsFrameMaxGapMs: 0, jsDroppedFrames: 0 }),
  }));
