import type { ReactNode } from "react";

import { useRecordCalendarPagerContentMount } from "../hooks/useRecordCalendarPagerContentMount";
import type { CalendarPerformancePagerId } from "../utils/calendarPerformance.types";

type CalendarPerformanceMountedPageProps = {
  pagerId: CalendarPerformancePagerId;
  children: ReactNode;
};

/** Measurement-only wrapper that records an actual page-content mount. */
export function CalendarPerformanceMountedPage({
  pagerId,
  children,
}: CalendarPerformanceMountedPageProps) {
  useRecordCalendarPagerContentMount(pagerId);
  return children;
}
