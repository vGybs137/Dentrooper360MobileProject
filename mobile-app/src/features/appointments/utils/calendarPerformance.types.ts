import type { DayKey } from "./calendar";

export type CalendarPerformanceDataset = "sparse" | "typical" | "dense";

export type CalendarPerformanceFixtureAppointment = {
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
  mountedContentPages: number;
  emptyPages: number;
  pageIndex: number;
};

export type CalendarPerformanceCacheSource = "month" | "week" | "day";

export type CalendarPerformanceFixtureRequest = {
  dataset: CalendarPerformanceDataset;
  anchorDayKey: DayKey;
};
