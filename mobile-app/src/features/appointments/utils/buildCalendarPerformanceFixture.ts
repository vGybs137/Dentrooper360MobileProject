import {
  CALENDAR_PERFORMANCE_FIXTURE_DAY_COUNT,
  CALENDAR_PERFORMANCE_SUBJECT_PREFIX,
} from "../constants/calendarPerformance.constants";

import { addDays } from "./calendar/addDays";
import { parseDayKey } from "./calendar/parseDayKey";
import { toDayKey } from "./calendar/toDayKey";
import { toLocalDate } from "./calendar/toLocalDate";
import type { DayKey } from "./calendar";
import type {
  CalendarPerformanceDataset,
  CalendarPerformanceFixtureAppointment,
} from "./calendarPerformance.types";

function localDateTime(
  dayKey: DayKey,
  hour: number,
  minute: number,
): Date {
  const date = toLocalDate(parseDayKey(dayKey));
  date.setHours(hour, minute, 0, 0);
  return date;
}

function addMinutes(start: Date, minutes: number): Date {
  return new Date(start.getTime() + minutes * 60 * 1000);
}

function fixtureSubject(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  index: number,
): string {
  const sequence = String(index + 1).padStart(2, "0");
  return `${CALENDAR_PERFORMANCE_SUBJECT_PREFIX} ${dataset} ${dayKey} ${sequence}`;
}

function sparseCountForDay(dayOffset: number): number {
  return dayOffset % 4;
}

function typicalCountForDay(dayOffset: number): number {
  return 12 + (dayOffset % 9);
}

function buildDayAppointments(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  count: number,
): CalendarPerformanceFixtureAppointment[] {
  const appointments: CalendarPerformanceFixtureAppointment[] = [];

  for (let index = 0; index < count; index += 1) {
    let startHour = 8 + (index % 8);
    let startMinute = (index % 2) * 15;
    let duration = 30 + (index % 3) * 15;

    if (dataset === "typical" && index < 2) {
      startHour = 10;
      startMinute = index * 15;
      duration = 45;
    }

    if (dataset === "dense") {
      if (index < 8) {
        startHour = 9;
        startMinute = 0;
        duration = 60;
      } else if (index < 12) {
        startHour = 9;
        startMinute = 15;
        duration = 90;
      } else {
        startHour = 8 + (index % 10);
        startMinute = (index % 4) * 15;
        duration = 30;
      }
    }

    const startTime = localDateTime(dayKey, startHour, startMinute);
    appointments.push({
      subject: fixtureSubject(dataset, dayKey, index),
      startTime,
      endTime: addMinutes(startTime, duration),
    });
  }

  return appointments;
}

function countForDataset(
  dataset: CalendarPerformanceDataset,
  dayOffset: number,
): number {
  if (dataset === "sparse") return sparseCountForDay(dayOffset);
  if (dataset === "typical") return typicalCountForDay(dayOffset);
  return 40;
}

/** Deterministic synthetic appointments for CAL-T-003 device campaigns. */
export function buildCalendarPerformanceFixture(
  dataset: CalendarPerformanceDataset,
  anchorDayKey: DayKey,
): CalendarPerformanceFixtureAppointment[] {
  const appointments: CalendarPerformanceFixtureAppointment[] = [];
  const anchor = parseDayKey(anchorDayKey);

  for (
    let dayOffset = 0;
    dayOffset < CALENDAR_PERFORMANCE_FIXTURE_DAY_COUNT;
    dayOffset += 1
  ) {
    const dayKey = toDayKey(addDays(anchor, dayOffset));
    appointments.push(
      ...buildDayAppointments(
        dataset,
        dayKey,
        countForDataset(dataset, dayOffset),
      ),
    );
  }

  return appointments;
}
