import { Easing } from "react-native-reanimated";

/** Shared slide easing used across auth, sheets, and details transitions. */
export const AUTH_SLIDE_EASING = Easing.bezier(0.05, 0.7, 0.1, 1);
