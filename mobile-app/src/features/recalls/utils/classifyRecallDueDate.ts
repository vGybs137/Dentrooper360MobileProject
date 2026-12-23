import dayjs from "dayjs";

import { hasRecallAppointment } from "./hasRecallAppointment";
import type { RecallDueBounds, RecallDueBucket } from "./recallKpis.types";

/**
 * Overdue = due date has passed and the recall has no linked appointment.
 * Past-due recalls with an appointment are treated as handled (`later`).
 */
export function classifyRecallDueDate(
  dueDate: Date | null | undefined,
  bounds: RecallDueBounds,
  appointmentId?: string | null,
): RecallDueBucket | null {
  if (!dueDate || Number.isNaN(dueDate.getTime())) {
    return null;
  }

  const due = dayjs(dueDate);
  if (due.isBefore(bounds.todayStart)) {
    return hasRecallAppointment(appointmentId) ? "later" : "overdue";
  }
  if (due.isBefore(bounds.tomorrowStart)) {
    return "dueToday";
  }
  if (due.isBefore(bounds.weekEndExclusive)) {
    return "dueThisWeek";
  }
  return "later";
}
