import type { Query } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { countCalendarPerformanceObservableSubscriptions } from "./countCalendarPerformanceObservableSubscriptions";

type AppointmentQuery = Query<Appointment>;

/** Count appointment query observers without replacing the Query prototype. */
export function wrapCalendarPerformanceAppointmentQuery(
  query: AppointmentQuery,
): AppointmentQuery {
  const originalObserve = query.observe.bind(query);
  const originalObserveWithColumns = query.observeWithColumns.bind(query);
  const originalExtend = query.extend.bind(query);

  query.observe = () =>
    countCalendarPerformanceObservableSubscriptions(originalObserve());
  query.observeWithColumns = (columnNames) =>
    countCalendarPerformanceObservableSubscriptions(
      originalObserveWithColumns(columnNames),
    );
  query.extend = ((...args: Parameters<AppointmentQuery["extend"]>) =>
    wrapCalendarPerformanceAppointmentQuery(
      originalExtend(...args),
    )) as AppointmentQuery["extend"];

  return query;
}
