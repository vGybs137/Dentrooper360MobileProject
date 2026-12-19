/** Current delete rule: only a positive balance blocks soft-delete. */
export function hasOutstandingPatientBalance(
  balance: number | null | undefined,
): boolean {
  return (balance ?? 0) > 0;
}
