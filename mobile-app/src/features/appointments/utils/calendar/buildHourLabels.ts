export type HourLabel = {
  /** 0–23 local hour. */
  hour: number;
  label: string;
};

/**
 * Hour labels for the time gutter and horizontal grid lines.
 * `endHour` is inclusive (e.g. 6–22 → 6am … 10pm rows).
 */
export function buildHourLabels(
  startHour: number,
  endHour: number,
  options?: {
    locale?: string;
    hour12?: boolean;
  },
): HourLabel[] {
  const start = Math.max(0, Math.min(startHour, 23));
  const end = Math.max(start, Math.min(endHour, 23));
  const formatter = new Intl.DateTimeFormat(options?.locale, {
    hour: "numeric",
    ...(options?.hour12 === undefined ? {} : { hour12: options.hour12 }),
  });
  const anchor = new Date(2000, 0, 1);
  const labels: HourLabel[] = [];

  for (let hour = start; hour <= end; hour++) {
    anchor.setHours(hour, 0, 0, 0);
    labels.push({ hour, label: formatter.format(anchor) });
  }

  return labels;
}
