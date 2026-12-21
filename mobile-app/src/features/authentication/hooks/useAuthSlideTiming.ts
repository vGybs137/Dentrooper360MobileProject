import { useMemo } from "react";

import { AUTH_SLIDE_EASING, getAuthSlideDuration } from "@/design-system";

export function useAuthSlideTiming() {
  const duration = getAuthSlideDuration();

  return useMemo(
    () => ({
      duration,
      easing: AUTH_SLIDE_EASING,
    }),
    [duration],
  );
}
