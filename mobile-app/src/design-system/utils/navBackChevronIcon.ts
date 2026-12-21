import { chevronLeftIcon, chevronRightIcon } from "../icons";

/** Back chevron that points toward the start edge in LTR/RTL. */
export function navBackChevronIcon(isRtl: boolean) {
  return isRtl ? chevronRightIcon : chevronLeftIcon;
}
