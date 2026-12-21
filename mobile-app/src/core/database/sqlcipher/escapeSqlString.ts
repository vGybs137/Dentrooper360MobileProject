export function escapeSqlString(value: string): string {
  return value.replaceAll("'", "''");
}
