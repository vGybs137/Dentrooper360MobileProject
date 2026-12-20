import { Easing } from "react-native-reanimated";

export const MONTH_QUICK_ADD_FOCUS_ANIMATION = {
  duration: 280,
  easing: Easing.bezier(0.05, 0.7, 0.1, 1),
} as const;
