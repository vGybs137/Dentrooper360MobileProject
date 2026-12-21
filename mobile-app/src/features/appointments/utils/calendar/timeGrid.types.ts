export type ClippedDayEvent = {
  /** Minutes from local midnight, inclusive start. */
  startMinutes: number;
  /** Minutes from local midnight, exclusive end in practice for layout height. */
  endMinutes: number;
};
