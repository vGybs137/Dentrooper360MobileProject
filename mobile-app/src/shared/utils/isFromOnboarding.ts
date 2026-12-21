import { parseRouteFlag } from "./parseRouteFlag";

export function isFromOnboarding(
  from: string | string[] | undefined,
): boolean {
  return parseRouteFlag(from, "onboarding");
}
