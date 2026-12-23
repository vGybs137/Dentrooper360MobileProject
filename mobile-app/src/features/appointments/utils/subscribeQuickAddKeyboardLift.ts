import type { RefObject } from "react";
import { Keyboard, Platform, type View } from "react-native";

/**
 * Reports how far the quick-add pill must lift to sit on the keyboard. Compares the keyboard top
 * with the pill's resting bottom rather than using the full keyboard height, because the field
 * already sits above the tab bar.
 */
export function subscribeQuickAddKeyboardLift(
  reservedRef: RefObject<View | null>,
  verticalPadRef: RefObject<number>,
  fallbackDuration: number,
  onLift: (lift: number, duration: number) => void,
): () => void {
  const showEvent =
    Platform.OS === "ios" ? "keyboardWillShow" : "keyboardDidShow";
  const hideEvent =
    Platform.OS === "ios" ? "keyboardWillHide" : "keyboardDidHide";

  const showSub = Keyboard.addListener(showEvent, (event) => {
    const duration = event.duration > 0 ? event.duration : fallbackDuration;
    const keyboardTop = event.endCoordinates.screenY;
    reservedRef.current?.measureInWindow((_x, y, _width, height) => {
      const pillBottom = y + height - verticalPadRef.current;
      onLift(pillBottom - keyboardTop, duration);
    });
  });
  const hideSub = Keyboard.addListener(hideEvent, (event) => {
    const duration =
      "duration" in event &&
      typeof event.duration === "number" &&
      event.duration > 0
        ? event.duration
        : fallbackDuration;
    onLift(0, duration);
  });

  return () => {
    showSub.remove();
    hideSub.remove();
  };
}
