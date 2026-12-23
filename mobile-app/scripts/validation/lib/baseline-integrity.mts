import {
  applyBaselinePathMappings,
  expandMappedPaths,
  parseAnonymousSymbol,
  remapBaselineMetric,
  remapBaselineViolation,
  type ArchitectureBaseline,
  type BaselineMetric,
  type BaselineViolation,
} from "./baseline.mts";

export type IntegrityFinding = {
  kind:
    | "unauthorized-violation-addition"
    | "unauthorized-metric-addition"
    | "unauthorized-metric-increase"
    | "unauthorized-resolved-history-removal"
    | "unauthorized-active-history-removal"
    | "invalid-path-mapping";
  detail: string;
};

export type IntegrityComparison = {
  findings: IntegrityFinding[];
  relocated: number;
  resolvedRemoved: number;
  ceilingReductions: number;
};

function violationKey(entry: BaselineViolation): string {
  return entry.fingerprint;
}

function metricKey(entry: BaselineMetric): string {
  return entry.fingerprint;
}

function expandViolationVariants(
  entry: BaselineViolation,
  mappings: Array<{ from: string; to: string }>,
): BaselineViolation[] {
  const results = [entry];
  const singleMapped = remapBaselineViolation(entry, mappings);
  if (singleMapped.fingerprint !== entry.fingerprint) {
    results.push(singleMapped);
  }
  const nonEntryMappings = mappings.filter((item) => item.from !== entry.file);
  for (const mappedFile of expandMappedPaths(entry.file, mappings)) {
    if (mappedFile === entry.file) continue;
    const variant = remapBaselineViolation(entry, [
      { from: entry.file, to: mappedFile },
      ...nonEntryMappings,
    ]);
    if (!results.some((existing) => existing.fingerprint === variant.fingerprint)) {
      results.push(variant);
    }
  }
  return results;
}

function expandMetricVariants(
  entry: BaselineMetric,
  mappings: Array<{ from: string; to: string }>,
): BaselineMetric[] {
  const results = [entry];
  const singleMapped = remapBaselineMetric(entry, mappings);
  if (singleMapped.fingerprint !== entry.fingerprint) {
    results.push(singleMapped);
  }
  for (const mappedFile of expandMappedPaths(entry.file, mappings)) {
    if (mappedFile === entry.file) continue;
    const variant = remapBaselineMetric(entry, [{ from: entry.file, to: mappedFile }]);
    if (!results.some((existing) => existing.fingerprint === variant.fingerprint)) {
      results.push(variant);
    }
  }
  return results;
}

function mappedPreviousViolations(
  previous: ArchitectureBaseline,
  mappings: Array<{ from: string; to: string }>,
): Map<string, BaselineViolation> {
  const mapped = new Map<string, BaselineViolation>();
  for (const entry of previous.violations) {
    for (const variant of expandViolationVariants(entry, mappings)) {
      mapped.set(violationKey(variant), entry);
    }
  }
  return mapped;
}

function mappedPreviousResolved(
  previous: ArchitectureBaseline,
  mappings: Array<{ from: string; to: string }>,
): Map<string, BaselineViolation> {
  const mapped = new Map<string, BaselineViolation>();
  for (const entry of previous.resolved) {
    for (const variant of expandViolationVariants(entry, mappings)) {
      mapped.set(violationKey(variant), entry);
    }
  }
  return mapped;
}

function mappedPreviousMetrics(
  previous: ArchitectureBaseline,
  mappings: Array<{ from: string; to: string }>,
): Map<string, BaselineMetric> {
  const mapped = new Map<string, BaselineMetric>();
  for (const entry of previous.metrics) {
    for (const variant of expandMetricVariants(entry, mappings)) {
      mapped.set(metricKey(variant), entry);
    }
  }
  return mapped;
}

export function compareBaselineIntegrity(
  previous: ArchitectureBaseline,
  current: ArchitectureBaseline,
): IntegrityComparison {
  const findings: IntegrityFinding[] = [];
  const mappings = current.pathMappings ?? [];
  let relocated = 0;
  let resolvedRemoved = 0;
  let ceilingReductions = 0;

  for (const mapping of mappings) {
    if (!mapping.from || !mapping.to || mapping.from === mapping.to) {
      findings.push({
        kind: "invalid-path-mapping",
        detail: `Path mapping ${mapping.from} -> ${mapping.to} is incomplete or a no-op.`,
      });
    }
  }

  const previousViolations = mappedPreviousViolations(previous, mappings);
  const previousResolved = mappedPreviousResolved(previous, mappings);
  const previousMetrics = mappedPreviousMetrics(previous, mappings);
  const currentMapped = applyBaselinePathMappings(current);
  const currentViolationKeys = new Set([
    ...current.violations.map(violationKey),
    ...currentMapped.violations.map(violationKey),
  ]);
  const currentResolvedKeys = new Set([
    ...current.resolved.map(violationKey),
    ...currentMapped.resolved.map(violationKey),
  ]);

  for (const entry of currentMapped.violations) {
    const original = previousViolations.get(entry.fingerprint);
    if (original) {
      if (original.file !== entry.file) {
        relocated += 1;
      }
      continue;
    }
    if (previousResolved.has(entry.fingerprint)) {
      findings.push({
        kind: "unauthorized-violation-addition",
        detail: `Resolved violation ${entry.fingerprint} was restored to the active baseline.`,
      });
      continue;
    }
    findings.push({
      kind: "unauthorized-violation-addition",
      detail: `Accepted violation ${entry.fingerprint} is not present in the previously approved baseline.`,
    });
  }

  for (const entry of previous.violations) {
    const variants = expandViolationVariants(entry, mappings);
    if (variants.some((variant) => currentViolationKeys.has(variant.fingerprint))) {
      continue;
    }
    if (variants.some((variant) => currentResolvedKeys.has(variant.fingerprint))) {
      resolvedRemoved += 1;
      continue;
    }
    findings.push({
      kind: "unauthorized-active-history-removal",
      detail: `Previously accepted violation ${entry.fingerprint} disappeared without a recorded resolution or relocation.`,
    });
  }

  for (const entry of previous.resolved) {
    const variants = expandViolationVariants(entry, mappings);
    if (variants.some((variant) => currentResolvedKeys.has(variant.fingerprint))) {
      continue;
    }
    findings.push({
      kind: "unauthorized-resolved-history-removal",
      detail: `Resolved violation history ${entry.fingerprint} was removed.`,
    });
  }

  const currentMetricKeys = new Set([
    ...current.metrics.map(metricKey),
    ...currentMapped.metrics.map(metricKey),
  ]);
  const consumedPreviousAnonFingerprints = new Set<string>();
  for (const entry of current.metrics) {
    const mappedEntry = remapBaselineMetric(entry, mappings);
    const exactPrev = previousMetrics.get(entry.fingerprint) ?? previousMetrics.get(mappedEntry.fingerprint);
    if (exactPrev) {
      consumedPreviousAnonFingerprints.add(exactPrev.fingerprint);
    }
  }

  for (const entry of current.metrics) {
    const mappedEntry = remapBaselineMetric(entry, mappings);
    let previousMetric = previousMetrics.get(entry.fingerprint) ?? previousMetrics.get(mappedEntry.fingerprint);
    if (!previousMetric) {
      const anon = parseAnonymousSymbol(entry.symbol);
      if (anon) {
        const candidates = previous.metrics
          .filter((prev) => {
            if (consumedPreviousAnonFingerprints.has(prev.fingerprint)) return false;
            if (prev.rule !== entry.rule) return false;
            const prevAnon = parseAnonymousSymbol(prev.symbol);
            if (prevAnon?.kind !== anon.kind) return false;
            const mappedPaths = expandMappedPaths(prev.file, mappings);
            return mappedPaths.includes(entry.file) || mappedPaths.includes(mappedEntry.file);
          })
          .sort((left, right) => {
            const leftLine = parseAnonymousSymbol(left.symbol)?.line ?? 0;
            const rightLine = parseAnonymousSymbol(right.symbol)?.line ?? 0;
            return Math.abs(leftLine - anon.line) - Math.abs(rightLine - anon.line);
          });
        if (candidates[0]) {
          previousMetric = candidates[0];
          consumedPreviousAnonFingerprints.add(previousMetric.fingerprint);
        }
      }
    }
    if (!previousMetric) {
      findings.push({
        kind: "unauthorized-metric-addition",
        detail: `Metric ceiling ${entry.fingerprint} is not present in the previously approved baseline.`,
      });
      continue;
    }
    if (previousMetric.file !== entry.file) {
      relocated += 1;
    }
    if (entry.ceiling > previousMetric.ceiling) {
      findings.push({
        kind: "unauthorized-metric-increase",
        detail: `Metric ceiling ${entry.fingerprint} increased from ${previousMetric.ceiling} to ${entry.ceiling}.`,
      });
    } else if (entry.ceiling < previousMetric.ceiling) {
      ceilingReductions += 1;
    }
  }

  for (const entry of previous.metrics) {
    if (consumedPreviousAnonFingerprints.has(entry.fingerprint)) {
      continue;
    }
    const variants = expandMetricVariants(entry, mappings);
    if (variants.some((variant) => currentMetricKeys.has(variant.fingerprint))) {
      continue;
    }
    if (variants.some((variant) => currentResolvedKeys.has(variant.fingerprint))) {
      resolvedRemoved += 1;
      continue;
    }
    findings.push({
      kind: "unauthorized-active-history-removal",
      detail: `Previously recorded metric ceiling ${entry.fingerprint} disappeared without relocation or resolution.`,
    });
  }

  return { findings, relocated, resolvedRemoved, ceilingReductions };
}

export type EslintBaselineEntry = {
  file: string;
  severity: string;
  ruleId: string | null;
  message: string;
  source: string;
  fatal: boolean;
  suppressed: boolean;
  count: number;
};

export type EslintBaseline = {
  version: number;
  diagnostics: EslintBaselineEntry[];
};

function eslintIdentity(entry: EslintBaselineEntry, file = entry.file): string {
  return JSON.stringify([
    file,
    entry.severity,
    entry.ruleId,
    entry.message,
    entry.source,
    entry.fatal,
    entry.suppressed,
    entry.count,
  ]);
}

function eslintSignatureWithoutFileOrCount(entry: EslintBaselineEntry): string {
  return JSON.stringify([
    entry.severity,
    entry.ruleId,
    entry.message,
    entry.fatal,
    entry.suppressed,
  ]);
}

export function compareEslintBaselineIntegrity(
  previous: EslintBaseline,
  current: EslintBaseline,
  mappings: Array<{ from: string; to: string }>,
  options?: { forbidUnsuppressed?: boolean },
): IntegrityComparison {
  const findings: IntegrityFinding[] = [];
  let relocated = 0;
  let resolvedRemoved = 0;

  if (options?.forbidUnsuppressed) {
    for (const entry of current.diagnostics) {
      if (!entry.suppressed) {
        findings.push({
          kind: "unauthorized-violation-addition",
          detail: `Active unsuppressed ESLint baseline allowances are retired: ${entry.file} ${entry.ruleId ?? "parse"} ${entry.message}`,
        });
      }
    }
  }

  const previousByIdentity = new Map<string, EslintBaselineEntry>();
  for (const entry of previous.diagnostics) {
    for (const mappedFile of expandMappedPaths(entry.file, mappings)) {
      previousByIdentity.set(eslintIdentity(entry, mappedFile), entry);
    }
  }

  const consumedSplitBudget = new Map<string, number>();

  for (const entry of current.diagnostics) {
    const exactMatch = previousByIdentity.get(eslintIdentity(entry));
    if (exactMatch) {
      if (exactMatch.file !== entry.file) {
        relocated += 1;
      }
      continue;
    }

    const sig = eslintSignatureWithoutFileOrCount(entry);
    const splitOrigin = previous.diagnostics.find((prev) => {
      if (eslintSignatureWithoutFileOrCount(prev) !== sig) {
        return false;
      }
      return expandMappedPaths(prev.file, mappings).includes(entry.file);
    });

    if (splitOrigin) {
      const budgetKey = `${splitOrigin.file}|${sig}`;
      const nextTotal = (consumedSplitBudget.get(budgetKey) ?? 0) + entry.count;
      consumedSplitBudget.set(budgetKey, nextTotal);
      if (nextTotal <= splitOrigin.count) {
        if (splitOrigin.file !== entry.file) {
          relocated += 1;
        }
        continue;
      }
    }

    findings.push({
      kind: "unauthorized-violation-addition",
      detail: `ESLint baseline added ${entry.file} ${entry.ruleId ?? "parse"} ${entry.message}`,
    });
  }

  const currentIdentities = new Set(current.diagnostics.map((entry) => eslintIdentity(entry)));
  for (const entry of previous.diagnostics) {
    const mappedFiles = expandMappedPaths(entry.file, mappings);
    const sig = eslintSignatureWithoutFileOrCount(entry);
    const preserved =
      mappedFiles.some((file) => currentIdentities.has(eslintIdentity(entry, file))) ||
      current.diagnostics.some(
        (cur) =>
          eslintSignatureWithoutFileOrCount(cur) === sig && mappedFiles.includes(cur.file),
      );
    if (!preserved) {
      resolvedRemoved += 1;
    }
  }

  return { findings, relocated, resolvedRemoved, ceilingReductions: 0 };
}
