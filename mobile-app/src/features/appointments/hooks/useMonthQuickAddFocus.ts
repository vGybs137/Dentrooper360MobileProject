import { useCallback, useEffect, useRef, useState } from "react";

const BLUR_HIDE_DELAY_MS = 180;

/** Focus state that survives the short blur gap while a patient suggestion is tapped. */
export function useMonthQuickAddFocus() {
  const blurTimeoutRef = useRef<ReturnType<typeof setTimeout> | null>(null);
  const [focused, setFocused] = useState(false);

  const clearBlurTimeout = useCallback(() => {
    if (blurTimeoutRef.current) {
      clearTimeout(blurTimeoutRef.current);
      blurTimeoutRef.current = null;
    }
  }, []);

  const handleFocus = useCallback(() => {
    clearBlurTimeout();
    setFocused(true);
  }, [clearBlurTimeout]);

  const handleBlur = useCallback(() => {
    clearBlurTimeout();
    blurTimeoutRef.current = setTimeout(() => {
      setFocused(false);
      blurTimeoutRef.current = null;
    }, BLUR_HIDE_DELAY_MS);
  }, [clearBlurTimeout]);

  useEffect(() => {
    return () => {
      clearBlurTimeout();
    };
  }, [clearBlurTimeout]);

  return { focused, setFocused, clearBlurTimeout, handleFocus, handleBlur };
}
