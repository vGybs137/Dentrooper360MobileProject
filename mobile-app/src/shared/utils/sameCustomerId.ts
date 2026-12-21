import { canonicalCustomerId } from "./canonicalCustomerId";

export function sameCustomerId(
  left: string | null | undefined,
  right: string | null | undefined,
): boolean {
  const a = canonicalCustomerId(left);
  const b = canonicalCustomerId(right);
  return a !== null && a === b;
}
