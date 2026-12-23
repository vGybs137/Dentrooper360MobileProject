export function parseRouteFlag(
  value: string | string[] | undefined,
  flag: string,
): boolean {
  return value === flag || value?.[0] === flag;
}
