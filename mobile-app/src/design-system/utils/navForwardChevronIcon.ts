import { chevronLeftIcon, chevronRightIcon } from "../icons";

/** Forward/disclosure chevron that points toward the end edge in LTR/RTL. */
export function navForwardChevronIcon(isRtl: boolean) {
  return isRtl ? chevronLeftIcon : chevronRightIcon;
}
