let activeAppointmentSubscriptions = 0;

/** Live appointment observer count for measurement sessions. */
export const calendarPerformanceSubscriptionCounter = {
  increment(): void {
    activeAppointmentSubscriptions += 1;
  },
  decrement(): void {
    activeAppointmentSubscriptions = Math.max(
      0,
      activeAppointmentSubscriptions - 1,
    );
  },
  read(): number {
    return activeAppointmentSubscriptions;
  },
  reset(): void {
    activeAppointmentSubscriptions = 0;
  },
};
