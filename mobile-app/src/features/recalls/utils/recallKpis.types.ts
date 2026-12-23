import type { Dayjs } from "dayjs";

export type RecallDueBucket = "overdue" | "dueToday" | "dueThisWeek" | "later";

export type RecallDueInput = {
  dueDate: Date;
  /** Linked appointment id; overdue only when missing after the due date. */
  appointmentId?: string | null;
};

export type RecallListKpis = {
  overdue: number;
  dueToday: number;
  dueThisWeek: number;
  /** Overdue / total active recalls, rounded percent; null when total is 0. */
  overdueRatioPercent: number | null;
  total: number;
};

export type RecallDueBounds = {
  todayStart: Dayjs;
  tomorrowStart: Dayjs;
  weekEndExclusive: Dayjs;
};
