import { classifyRecallDueDate } from "./classifyRecallDueDate";
import type {
  RecallDueBounds,
  RecallDueBucket,
  RecallDueInput,
} from "./recallKpis.types";

const BUCKET_ORDER: Record<RecallDueBucket, number> = {
  overdue: 0,
  dueToday: 1,
  dueThisWeek: 2,
  later: 3,
};

/** Sort by urgency: overdue -> due today -> this week -> later, then by due date. */
export function compareRecallsByUrgency(
  a: RecallDueInput,
  b: RecallDueInput,
  bounds: RecallDueBounds,
): number {
  const aBucket =
    classifyRecallDueDate(a.dueDate, bounds, a.appointmentId) ?? "later";
  const bBucket =
    classifyRecallDueDate(b.dueDate, bounds, b.appointmentId) ?? "later";

  if (aBucket !== bBucket) {
    return BUCKET_ORDER[aBucket] - BUCKET_ORDER[bBucket];
  }

  return a.dueDate.getTime() - b.dueDate.getTime();
}
