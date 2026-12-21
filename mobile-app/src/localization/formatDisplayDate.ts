import dayjs from "dayjs";

import { t } from "./t";

/** Display date as `D MMM, YYYY`, or empty placeholder when missing/invalid. */
export function formatDisplayDate(
  value: Date | null | undefined,
  emptyLabel?: string,
): { value: string; empty: boolean } {
  const resolvedEmpty = emptyLabel ?? t("common:empty.notSet");
  if (!value || Number.isNaN(value.getTime())) {
    return { value: resolvedEmpty, empty: true };
  }

  return { value: dayjs(value).format("D MMM, YYYY"), empty: false };
}
