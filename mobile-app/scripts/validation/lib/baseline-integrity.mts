import {
  applyBaselinePathMappings,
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

function mappedPreviousViolations(
  previous: ArchitectureBaseline,
  mappings: Array<{ from: string; to: string }>,
): Map<string, BaselineViolation> {
  const mapped = new Map<string, BaselineViolation>();
  for (const entry of previous.violations) {
    mapped.set(violationKey(entry), entry);
    const relocated = remapBaselineViolation(entry, mappings);
    mapped.set(violationKey(relocated), relocated);
  }
  return mapped;
}

function mappedPreviousResolved(
  previous: ArchitectureBaseline,
  mappings: Array<{ from: string; to: string }>,
): Map<string, BaselineViolation> {
  const mapped = new Map<string, BaselineViolation>();
  for (const entry of previous.resolved) {
    mapped.set(violationKey(entry), entry);
    const relocated = remapBaselineViolation(entry, mappings);
    mapped.set(violationKey(relocated), relocated);
  }
  return mapped;
}

function mappedPreviousMetrics(
  previous: ArchitectureBaseline,
  mappings: Array<{ from: string; to: string }>,
): Map<string, BaselineMetric> {
  const mapped = new Map<string, BaselineMetric>();
  for (const entry of previous.metrics) {
    mapped.set(metricKey(entry), entry);
    const relocated = remapBaselineMetric(entry, mappings);
    mapped.set(metricKey(relocated), relocated);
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
  const currentViolationKeys = new Set(currentMapped.violations.map(violationKey));
  const currentResolvedKeys = new Set(currentMapped.resolved.map(violationKey));

  for (const entry of currentMapped.violations) {
    if (previousViolations.has(entry.fingerprint)) {
      const original = previous.violations.find(
        (item) =>
          item.fingerprint === entry.fingerprint ||
          remapBaselineViolation(item, mappings).fingerprint === entry.fingerprint,
      );
      if (original && original.file !== entry.file) {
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
    const mapped = remapBaselineViolation(entry, mappings);
    if (currentViolationKeys.has(mapped.fingerprint) || currentViolationKeys.has(entry.fingerprint)) {
      continue;
    }
    if (currentResolvedKeys.has(mapped.fingerprint) || currentResolvedKeys.has(entry.fingerprint)) {
      resolvedRemoved += 1;
      continue;
    }
    findings.push({
      kind: "unauthorized-active-history-removal",
      detail: `Previously accepted violation ${entry.fingerprint} disappeared without a recorded resolution or relocation.`,
    });
  }

  for (const entry of previous.resolved) {
    const mapped = remapBaselineViolation(entry, mappings);
    if (currentResolvedKeys.has(mapped.fingerprint) || currentResolvedKeys.has(entry.fingerprint)) {
      continue;
    }
    findings.push({
      kind: "unauthorized-resolved-history-removal",
      detail: `Resolved violation history ${entry.fingerprint} was removed.`,
    });
  }

  const currentMetricKeys = new Set(currentMapped.metrics.map(metricKey));
  for (const entry of currentMapped.metrics) {
    const previousMetric = previousMetrics.get(entry.fingerprint);
    if (!previousMetric) {
      findings.push({
        kind: "unauthorized-metric-addition",
        detail: `Metric ceiling ${entry.fingerprint} is not present in the previously approved baseline.`,
      });
      continue;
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
    const mapped = remapBaselineMetric(entry, mappings);
    if (currentMetricKeys.has(mapped.fingerprint) || currentMetricKeys.has(entry.fingerprint)) {
      continue;
    }
    findings.push({
      kind: "unauthorized-active-history-removal",
      detail: `Previously recorded metric ceiling ${entry.fingerprint} disappeared without relocation.`,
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

export function compareEslintBaselineIntegrity(
  previous: EslintBaseline,
  current: EslintBaseline,
  mappings: Array<{ from: string; to: string }>,
): IntegrityComparison {
  const findings: IntegrityFinding[] = [];
  let relocated = 0;
  let resolvedRemoved = 0;

  const previousByIdentity = new Map<string, EslintBaselineEntry>();
  for (const entry of previous.diagnostics) {
    previousByIdentity.set(eslintIdentity(entry), entry);
    const mappedFile = mappings.find((mapping) => mapping.from === entry.file)?.to ?? entry.file;
    previousByIdentity.set(eslintIdentity(entry, mappedFile), entry);
  }

  const currentIdentities = new Set(current.diagnostics.map((entry) => eslintIdentity(entry)));

  for (const entry of current.diagnostics) {
    const previousEntry = previousByIdentity.get(eslintIdentity(entry));
    if (!previousEntry) {
      findings.push({
        kind: "unauthorized-violation-addition",
        detail: `ESLint baseline added ${entry.file} ${entry.ruleId ?? "parse"} ${entry.message}`,
      });
      continue;
    }
    if (previousEntry.file !== entry.file) {
      relocated += 1;
    }
  }

  for (const entry of previous.diagnostics) {
    const mappedFile = mappings.find((mapping) => mapping.from === entry.file)?.to ?? entry.file;
    if (currentIdentities.has(eslintIdentity(entry)) || currentIdentities.has(eslintIdentity(entry, mappedFile))) {
      continue;
    }
    resolvedRemoved += 1;
  }

  return { findings, relocated, resolvedRemoved, ceilingReductions: 0 };
}
