import type { Collection, Database } from "@nozbe/watermelondb";

import type { Appointment } from "@/core/database";

import { calendarPerformanceSubscriptionCounter } from "./calendarPerformanceSubscriptionCounter";
import { isCalendarPerformanceBaselineEnabled } from "./isCalendarPerformanceBaselineEnabled";
import { wrapCalendarPerformanceAppointmentQuery } from "./wrapCalendarPerformanceAppointmentQuery";

type AppointmentCollection = Collection<Appointment>;
type AppointmentQueryFn = AppointmentCollection["query"];

let probedCollection: AppointmentCollection | null = null;
let originalQuery: AppointmentQueryFn | null = null;

/**
 * Database-scoped appointment observer counter.
 * Inactive unless CAL-T-003 measurement tooling is enabled.
 */
export const calendarPerformanceSubscriptionProbe = {
  install(database: Database): void {
    if (!isCalendarPerformanceBaselineEnabled()) {
      return;
    }

    const collection = database.get<Appointment>("appointments");
    if (probedCollection === collection) {
      return;
    }

    this.uninstall();
    originalQuery = collection.query;
    probedCollection = collection;
    collection.query = ((...args: Parameters<AppointmentQueryFn>) =>
      wrapCalendarPerformanceAppointmentQuery(
        originalQuery!.apply(collection, args),
      )) as AppointmentQueryFn;
  },

  uninstall(): void {
    if (probedCollection && originalQuery) {
      probedCollection.query = originalQuery;
    }
    probedCollection = null;
    originalQuery = null;
    calendarPerformanceSubscriptionCounter.reset();
  },

  isInstalled(): boolean {
    return probedCollection != null;
  },
};
