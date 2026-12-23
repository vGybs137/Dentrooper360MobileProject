export function rawColumnId(
  record: { _raw: object },
  column: string,
): string | null {
  const value = (record._raw as Record<string, unknown>)[column];
  if (typeof value !== "string") {
    return null;
  }

  const trimmed = value.trim();
  return trimmed.length > 0 ? trimmed : null;
}
