import { useSegments } from "expo-router";

import { isClinicAppSegment } from "./isClinicAppSegment";

export function useIsOnClinicAppRoute(): boolean {
  const segments = useSegments();
  return segments.some((segment) => isClinicAppSegment(segment));
}
