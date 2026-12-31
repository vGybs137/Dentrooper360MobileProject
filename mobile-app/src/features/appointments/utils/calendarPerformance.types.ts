import type { DayKey } from "./calendar";

export type CalendarPerformanceDataset =
  | "sparse"
  | "typical"
  | "dense"
  | "overnight"
  | "multiDay"
  | "outOfHours"
  | "dst"
  | "largeHistory"
  | "campaign";

export type CalendarPerformanceFixtureOptions = {
  dayCount?: number;
};

export type CalendarPerformanceFixtureAppointment = {
  fixtureKey: string;
  subject: string;
  startTime: Date;
  endTime: Date;
};

export type CalendarPerformancePagerId =
  | "month"
  | "month-week"
  | "week"
  | "day";

export type CalendarPerformancePagerMount = {
  pageCount: number;
  calculatedMountedPages: number;
  actualMountedPages: number;
  emptyPages: number;
  pageIndex: number;
};

export type CalendarPerformanceCacheSource = "month" | "week" | "day";

export type CalendarPerformanceFixtureRegistry = {
  clinicId: string;
  dataset: CalendarPerformanceDataset | null;
  ids: string[];
};

export type CalendarPerformanceFixtureRequest = {
  dataset: CalendarPerformanceDataset;
  anchorDayKey: DayKey;
};
