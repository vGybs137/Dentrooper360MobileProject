import { useEffect, type RefObject } from "react";
import type { View } from "react-native";
import {
  interpolate,
  useAnimatedStyle,
  useSharedValue,
  withTiming,
} from "react-native-reanimated";

import {
  MONTH_QUICK_ADD_COLLAPSED_HEIGHT,
  MONTH_QUICK_ADD_EXPANDED_HEIGHT,
} from "../constants/schedule.constants";
import { MONTH_QUICK_ADD_FOCUS_ANIMATION } from "../constants/monthQuickAdd.constants";
import { subscribeQuickAddKeyboardLift } from "../utils/subscribeQuickAddKeyboardLift";

type MonthQuickAddMotionOptions = {
  focused: boolean;
  sideInset: number;
  reservedRef: RefObject<View | null>;
  verticalPadRef: RefObject<number>;
};

/** Focus expansion and keyboard lift for the month quick-add pill. */
export function useMonthQuickAddMotion({
  focused,
  sideInset,
  reservedRef,
  verticalPadRef,
}: MonthQuickAddMotionOptions) {
  const focusProgress = useSharedValue(0);
  /** How far to lift the pill so it sits on the keyboard (not full keyboard height). */
  const liftSV = useSharedValue(0);

  useEffect(() => {
    focusProgress.value = withTiming(focused ? 1 : 0, MONTH_QUICK_ADD_FOCUS_ANIMATION);
    if (!focused) {
      liftSV.value = withTiming(0, MONTH_QUICK_ADD_FOCUS_ANIMATION);
    }
  }, [focused, focusProgress, liftSV]);

  useEffect(
    () =>
      subscribeQuickAddKeyboardLift(
        reservedRef,
        verticalPadRef,
        MONTH_QUICK_ADD_FOCUS_ANIMATION.duration,
        (lift, duration) => {
          liftSV.value = withTiming(Math.max(0, lift), {
            duration: duration > 0 ? duration : MONTH_QUICK_ADD_FOCUS_ANIMATION.duration,
            easing: MONTH_QUICK_ADD_FOCUS_ANIMATION.easing,
          });
        },
      ),
    [liftSV, reservedRef, verticalPadRef],
  );

  const liftStyle = useAnimatedStyle(() => ({
    transform: [{ translateY: -liftSV.value * focusProgress.value }],
  }));

  const pillChromeStyle = useAnimatedStyle(() => ({
    height: interpolate(
      focusProgress.value,
      [0, 1],
      [MONTH_QUICK_ADD_COLLAPSED_HEIGHT, MONTH_QUICK_ADD_EXPANDED_HEIGHT],
    ),
    marginHorizontal: interpolate(focusProgress.value, [0, 1], [sideInset, 0]),
  }));

  return { liftStyle, pillChromeStyle };
}
