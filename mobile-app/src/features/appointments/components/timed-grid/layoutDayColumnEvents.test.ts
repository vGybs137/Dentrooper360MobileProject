import assert from "node:assert/strict";

import type { MonthDayEventPreview } from "../../types";
import type { DayKey } from "../../utils/calendar";

import { layoutDayColumnEvents } from "./layoutDayColumnEvents";

const DAY = "2026-08-14" as DayKey;
const PX_PER_MINUTE = 1;
const HOUR_GAP = 0;
const START_HOUR = 6;
const END_HOUR = 22;
const GRID_INSET = 0;

function localMs(hour: number, minute = 0, day = 14): number {
  return new Date(2026, 7, day, hour, minute, 0, 0).getTime();
}

function preview(
  id: string,
  startHour: number,
  endHour: number,
  startDay = 14,
  endDay = 14,
): MonthDayEventPreview {
  return {
    id,
    title: id,
    color: null,
    typeName: null,
    startTime: localMs(startHour, 0, startDay),
    endTime: localMs(endHour, 0, endDay),
  };
}

function layout(events: MonthDayEventPreview[]) {
  return layoutDayColumnEvents(
    events,
    DAY,
    START_HOUR,
    END_HOUR,
    PX_PER_MINUTE,
    HOUR_GAP,
    GRID_INSET,
  );
}

{
  const events = [preview("morning", 9, 10), preview("later", 11, 12)];
  const first = layout(events);
  const second = layout(events);
  assert.deepEqual(first, second, "layout is deterministic for the same inputs");
  assert.equal(first.events.length, 2);
  assert.equal(first.overflows.length, 0);
  assert.equal(first.events[0]?.top, (9 - START_HOUR) * 60);
  assert.equal(first.events[0]?.height, 60);
  assert.equal(first.events[0]?.left, 0);
  assert.equal(first.events[0]?.width, 1);
}

{
  const overlapping = layout([preview("a", 9, 11), preview("b", 10, 12)]);
  assert.equal(overlapping.events.length, 2);
  assert.equal(overlapping.events[0]?.width, 0.5);
  assert.equal(overlapping.events[1]?.width, 0.5);
  assert.notEqual(overlapping.events[0]?.left, overlapping.events[1]?.left);
}

{
  const dense = layout(
    Array.from({ length: 6 }, (_, index) => preview(`e${index}`, 9, 10)),
  );
  assert.equal(dense.events.length, 3);
  assert.equal(dense.overflows.length, 1);
  assert.equal(dense.overflows[0]?.count, 3);
  assert.ok((dense.events[0]?.width ?? 1) < 1 / 3);
}

// Current grid omits events that do not intersect working hours (CAL-F-013).
// Target keeps them visible with distinction (CAL-D-005).
{
  const outside = layout([
    preview("early", 4, 5),
    {
      id: "late",
      title: "late",
      color: null,
      typeName: null,
      startTime: localMs(23, 0),
      endTime: localMs(23, 30),
    },
  ]);
  assert.equal(outside.events.length, 0);
  assert.equal(outside.overflows.length, 0);
}

{
  const straddling = layout([
    {
      id: "straddle",
      title: "straddle",
      color: null,
      typeName: null,
      startTime: localMs(5, 30),
      endTime: localMs(6, 30),
    },
  ]);
  assert.equal(straddling.events.length, 1);
  assert.equal(straddling.events[0]?.top, 0);
  assert.equal(straddling.events[0]?.height, 30);
}

{
  const overnight = layout([
    {
      id: "overnight",
      title: "overnight",
      color: null,
      typeName: null,
      startTime: localMs(23, 0, 13),
      endTime: localMs(7, 0, 14),
    },
  ]);
  assert.equal(
    overnight.events.length,
    1,
    "continuation that reaches working hours is clipped into the window",
  );
  assert.equal(overnight.events[0]?.top, 0);
  assert.equal(overnight.events[0]?.height, 60);
}

{
  const otherDay = layout([preview("other", 9, 10, 15, 15)]);
  assert.equal(otherDay.events.length, 0);
}

console.log("layoutDayColumnEvents.test.ts: all tests passed");
