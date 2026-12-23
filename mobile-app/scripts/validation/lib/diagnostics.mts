export type Severity = "error" | "warning" | "review";

export type Diagnostic = {
  rule: string;
  severity: Severity;
  file: string;
  line: number | null;
  target: string | null;
  symbol: string | null;
  reason: string;
  metric?: number;
};

export function fingerprint(diagnostic: Diagnostic): string {
  const target = diagnostic.target ?? diagnostic.symbol ?? "";
  return `${diagnostic.rule}|${diagnostic.file}|${target}`;
}

export function formatDiagnostic(diagnostic: Diagnostic): string {
  const location = diagnostic.line ? `${diagnostic.file}:${diagnostic.line}` : diagnostic.file;
  const target = diagnostic.target ? ` -> ${diagnostic.target}` : "";
  const symbol = diagnostic.symbol ? ` [${diagnostic.symbol}]` : "";
  return `${diagnostic.severity.toUpperCase()} ${diagnostic.rule} ${location}${target}${symbol}: ${diagnostic.reason}`;
}

export function sortDiagnostics(diagnostics: Diagnostic[]): Diagnostic[] {
  return [...diagnostics].sort((left, right) => {
    return (
      left.file.localeCompare(right.file) ||
      (left.line ?? 0) - (right.line ?? 0) ||
      left.rule.localeCompare(right.rule) ||
      (left.target ?? "").localeCompare(right.target ?? "") ||
      (left.symbol ?? "").localeCompare(right.symbol ?? "")
    );
  });
}
