import {
  CALENDAR_PERFORMANCE_FIXTURE_DAY_COUNT,
  CALENDAR_PERFORMANCE_GRID_END_HOUR,
  CALENDAR_PERFORMANCE_GRID_START_HOUR,
  CALENDAR_PERFORMANCE_LARGE_HISTORY_DAY_COUNT,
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
  CalendarPerformanceFixtureOptions,
} from "./calendarPerformance.types";

function localDateTime(dayKey: DayKey, hour: number, minute: number): Date {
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

function fixtureKey(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  index: number,
): string {
  return `${dataset}:${dayKey}:${index}`;
}

function appointment(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  index: number,
  startTime: Date,
  endTime: Date,
): CalendarPerformanceFixtureAppointment {
  return {
    fixtureKey: fixtureKey(dataset, dayKey, index),
    subject: fixtureSubject(dataset, dayKey, index),
    startTime,
    endTime,
  };
}

function sparseCountForDay(dayOffset: number): number {
  return dayOffset % 4;
}

function typicalCountForDay(dayOffset: number): number {
  return 12 + (dayOffset % 9);
}

function typicalLikeAppointments(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  count: number,
  dense: boolean,
): CalendarPerformanceFixtureAppointment[] {
  const appointments: CalendarPerformanceFixtureAppointment[] = [];

  for (let index = 0; index < count; index += 1) {
    let startHour = 8 + (index % 8);
    let startMinute = (index % 2) * 15;
    let duration = 30 + (index % 3) * 15;

    if ((dataset === "typical" || dataset === "campaign") && index < 2) {
      startHour = 10;
      startMinute = index * 15;
      duration = 45;
    }

    if (dense) {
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
    appointments.push(
      appointment(dataset, dayKey, index, startTime, addMinutes(startTime, duration)),
    );
  }

  return appointments;
}

function extraCampaignAppointments(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  nextDayKey: DayKey,
  startIndex: number,
): CalendarPerformanceFixtureAppointment[] {
  const overnightStart = localDateTime(dayKey, 22, 0);
  const overnightEnd = localDateTime(nextDayKey, 1, 0);
  const multiDayStart = localDateTime(dayKey, 11, 0);
  const multiDayEnd = localDateTime(
    toDayKey(addDays(parseDayKey(dayKey), 2)),
    12,
    0,
  );
  const beforeOpen = localDateTime(dayKey, CALENDAR_PERFORMANCE_GRID_START_HOUR - 1, 0);
  const afterClose = localDateTime(dayKey, CALENDAR_PERFORMANCE_GRID_END_HOUR, 30);
  const dstEarly = localDateTime(dayKey, 0, 30);
  const dstLate = localDateTime(dayKey, 23, 30);

  return [
    appointment(dataset, dayKey, startIndex, overnightStart, overnightEnd),
    appointment(dataset, dayKey, startIndex + 1, multiDayStart, multiDayEnd),
    appointment(
      dataset,
      dayKey,
      startIndex + 2,
      beforeOpen,
      addMinutes(beforeOpen, 45),
    ),
    appointment(
      dataset,
      dayKey,
      startIndex + 3,
      afterClose,
      addMinutes(afterClose, 45),
    ),
    appointment(dataset, dayKey, startIndex + 4, dstEarly, addMinutes(dstEarly, 30)),
    appointment(dataset, dayKey, startIndex + 5, dstLate, addMinutes(dstLate, 30)),
  ];
}

function dayCountFor(
  dataset: CalendarPerformanceDataset,
  options?: CalendarPerformanceFixtureOptions,
): number {
  if (options?.dayCount != null) {
    return options.dayCount;
  }
  if (dataset === "largeHistory") {
    return CALENDAR_PERFORMANCE_LARGE_HISTORY_DAY_COUNT;
  }
  return CALENDAR_PERFORMANCE_FIXTURE_DAY_COUNT;
}

function appointmentsForDay(
  dataset: CalendarPerformanceDataset,
  dayKey: DayKey,
  nextDayKey: DayKey,
  dayOffset: number,
): CalendarPerformanceFixtureAppointment[] {
  if (dataset === "sparse" || dataset === "largeHistory") {
    return typicalLikeAppointments(dataset, dayKey, sparseCountForDay(dayOffset), false);
  }
  if (dataset === "typical") {
    return typicalLikeAppointments(dataset, dayKey, typicalCountForDay(dayOffset), false);
  }
  if (dataset === "dense") {
    return typicalLikeAppointments(dataset, dayKey, 40, true);
  }
  if (dataset === "overnight") {
    return [appointment(dataset, dayKey, 0, localDateTime(dayKey, 22, 0), localDateTime(nextDayKey, 1, 0))];
  }
  if (dataset === "multiDay") {
    return [appointment(dataset, dayKey, 0, localDateTime(dayKey, 10, 0), localDateTime(toDayKey(addDays(parseDayKey(dayKey), 2)), 11, 0))];
  }
  if (dataset === "outOfHours") {
    const beforeOpen = localDateTime(dayKey, 5, 0);
    const afterClose = localDateTime(dayKey, 22, 30);
    return [
      appointment(dataset, dayKey, 0, beforeOpen, addMinutes(beforeOpen, 45)),
      appointment(dataset, dayKey, 1, afterClose, addMinutes(afterClose, 45)),
    ];
  }
  if (dataset === "dst") {
    const early = localDateTime(dayKey, 0, 30);
    const late = localDateTime(dayKey, 23, 30);
    return [
      appointment(dataset, dayKey, 0, early, addMinutes(early, 30)),
      appointment(dataset, dayKey, 1, late, addMinutes(late, 30)),
    ];
  }

  const typical = typicalLikeAppointments(dataset, dayKey, typicalCountForDay(dayOffset), false);
  return [...typical, ...extraCampaignAppointments(dataset, dayKey, nextDayKey, typical.length)];
}

/** Deterministic synthetic appointments for CAL-T-003 device campaigns. */
export function buildCalendarPerformanceFixture(
  dataset: CalendarPerformanceDataset,
  anchorDayKey: DayKey,
  options?: CalendarPerformanceFixtureOptions,
): CalendarPerformanceFixtureAppointment[] {
  const appointments: CalendarPerformanceFixtureAppointment[] = [];
  const anchor = parseDayKey(anchorDayKey);
  const dayCount = dayCountFor(dataset, options);

  for (let dayOffset = 0; dayOffset < dayCount; dayOffset += 1) {
    const day = addDays(anchor, dayOffset);
    const dayKey = toDayKey(day);
    const nextDayKey = toDayKey(addDays(day, 1));
    appointments.push(
      ...appointmentsForDay(dataset, dayKey, nextDayKey, dayOffset),
    );
  }

  return appointments;
}
