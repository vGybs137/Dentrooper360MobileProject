import { parseRouteFlag } from "./parseRouteFlag";

export function isIntroFromSplash(
  intro: string | string[] | undefined,
): boolean {
  return parseRouteFlag(intro, "1");
}
