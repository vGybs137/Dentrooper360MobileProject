import type {
  CalendarPerformanceDataset,
  CalendarPerformanceFixtureRegistry,
} from "./calendarPerformance.types";

const DATASETS = new Set<CalendarPerformanceDataset>([
  "sparse",
  "typical",
  "dense",
  "overnight",
  "multiDay",
  "outOfHours",
  "dst",
  "largeHistory",
  "campaign",
]);

function isDataset(value: unknown): value is CalendarPerformanceDataset {
  return typeof value === "string" && DATASETS.has(value as CalendarPerformanceDataset);
}

/** Parse a persisted fixture identity registry. Invalid files fail closed. */
export function parseCalendarPerformanceFixtureRegistry(
  raw: string,
  clinicId: string,
): CalendarPerformanceFixtureRegistry {
  const parsed: unknown = JSON.parse(raw);
  if (parsed == null || typeof parsed !== "object") {
    throw new Error("Calendar performance fixture registry is invalid.");
  }

  const record = parsed as Record<string, unknown>;
  if (record.clinicId !== clinicId) {
    throw new Error("Calendar performance fixture registry clinic mismatch.");
  }
  if (!Array.isArray(record.ids) || record.ids.some((id) => typeof id !== "string")) {
    throw new Error("Calendar performance fixture registry ids are invalid.");
  }

  return {
    clinicId,
    dataset: isDataset(record.dataset) ? record.dataset : null,
    ids: record.ids,
  };
}
