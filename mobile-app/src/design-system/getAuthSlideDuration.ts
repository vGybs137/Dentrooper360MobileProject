import { semantic } from "./tokens";

export function getAuthSlideDuration(): number {
  return semantic.motion.overlay.duration + semantic.motion.enter.duration;
}
