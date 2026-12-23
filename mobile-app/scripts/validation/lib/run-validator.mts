import { compareWithBaseline, loadBaseline } from "./baseline.mts";
import { formatDiagnostic, sortDiagnostics, type Diagnostic } from "./diagnostics.mts";
import { loadPolicy } from "./policy.mts";

export type ValidatorName = "architecture" | "naming" | "responsibilities";

export function runValidator(
  projectRoot: string,
  validator: ValidatorName,
  analyze: (loaded: ReturnType<typeof loadPolicy>) => Diagnostic[],
): number {
  const loaded = loadPolicy(projectRoot);
  const diagnostics = sortDiagnostics(analyze(loaded));
  const baseline = loadBaseline(projectRoot);

  if (baseline.violations.length > 0) {
    console.error(
      `ERROR BASELINE-ACTIVE-VIOLATION: active migration violation allowances are retired; architecture-baseline.json violations must remain empty (found ${baseline.violations.length}).`,
    );
    return 1;
  }

  const prefix = validator === "architecture" ? "ARCH-" : validator === "naming" ? "NAME-" : "RESP-";
  const comparison = compareWithBaseline(diagnostics, baseline, prefix);

  console.log(`${validator}: ${diagnostics.length} current findings`);
  console.log(`${validator}: ${comparison.accepted.length} accepted ratchet ceilings`);
  console.log(`${validator}: ${comparison.introduced.length} new or reintroduced findings`);
  console.log(`${validator}: ${comparison.metricRegressions.length} metric regressions`);
  console.log(`${validator}: ${comparison.stale.length} resolved baseline entries still recorded`);

  for (const diagnostic of comparison.introduced) {
    console.error(formatDiagnostic(diagnostic));
  }
  for (const diagnostic of comparison.metricRegressions) {
    console.error(formatDiagnostic(diagnostic));
  }
  for (const stale of comparison.stale) {
    console.error(
      `ERROR BASELINE-STALE ${stale.file}: resolved violation ${stale.fingerprint} is still in architecture-baseline.json and must be removed.`,
    );
  }

  if (comparison.introduced.length > 0 || comparison.metricRegressions.length > 0 || comparison.stale.length > 0) {
    return 1;
  }
  return 0;
}
