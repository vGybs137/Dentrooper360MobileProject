import dayjs, { type Dayjs } from "dayjs";

import type { WeekdayIndex } from "@/features/appointments";

import { classifyRecallDueDate } from "./classifyRecallDueDate";
import { getRecallDueBounds } from "./getRecallDueBounds";
import type { RecallDueInput, RecallListKpis } from "./recallKpis.types";

export function computeRecallListKpis(
  recalls: RecallDueInput[],
  referenceDate: Dayjs = dayjs(),
  weekStartsOn: WeekdayIndex = 1,
): RecallListKpis {
  const bounds = getRecallDueBounds(referenceDate, weekStartsOn);
  let overdue = 0;
  let dueToday = 0;
  let dueThisWeek = 0;

  for (const recall of recalls) {
    const bucket = classifyRecallDueDate(
      recall.dueDate,
      bounds,
      recall.appointmentId,
    );
    if (bucket === "overdue") {
      overdue += 1;
    } else if (bucket === "dueToday") {
      dueToday += 1;
    } else if (bucket === "dueThisWeek") {
      dueThisWeek += 1;
    }
  }

  const total = recalls.length;

  return {
    overdue,
    dueToday,
    dueThisWeek,
    overdueRatioPercent:
      total === 0 ? null : Math.round((overdue / total) * 100),
    total,
  };
}
