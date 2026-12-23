import fs from "node:fs";
import path from "node:path";
import { fingerprint, type Diagnostic } from "./diagnostics.mts";
import { loadJson } from "./load-json.mts";
import { toPosix } from "./paths.mts";

export type BaselineViolation = {
  fingerprint: string;
  rule: string;
  file: string;
  target: string | null;
  symbol: string | null;
};

export type BaselineMetric = {
  fingerprint: string;
  rule: string;
  file: string;
  symbol: string | null;
  ceiling: number;
};

export type ArchitectureBaseline = {
  version: number;
  sourceCommit: string;
  generatedFrom: string;
  pathMappings: Array<{ from: string; to: string }>;
  violations: BaselineViolation[];
  metrics: BaselineMetric[];
  resolved: BaselineViolation[];
};

export function emptyBaseline(): ArchitectureBaseline {
  return {
    version: 1,
    sourceCommit: "",
    generatedFrom: "",
    pathMappings: [],
    violations: [],
    metrics: [],
    resolved: [],
  };
}

export function loadBaseline(projectRoot: string): ArchitectureBaseline {
  const baselinePath = path.join(projectRoot, "architecture-baseline.json");
  if (!fs.existsSync(baselinePath)) {
    return emptyBaseline();
  }
  return loadJson<ArchitectureBaseline>(baselinePath);
}

export function applyPathMapping(filePath: string, mappings: Array<{ from: string; to: string }>): string {
  let current = toPosix(filePath);
  const visited = new Set<string>([current]);
  while (true) {
    const mapping = mappings.find((entry) => entry.from === current);
    if (!mapping || visited.has(mapping.to)) {
      return current;
    }
    visited.add(mapping.to);
    current = mapping.to;
  }
}

export function expandMappedPaths(filePath: string, mappings: Array<{ from: string; to: string }>): string[] {
  const start = toPosix(filePath);
  const visited = new Set<string>([start]);
  const queue = [start];
  while (queue.length > 0) {
    const current = queue.shift()!;
    for (const mapping of mappings) {
      if (mapping.from === current && !visited.has(mapping.to)) {
        visited.add(mapping.to);
        queue.push(mapping.to);
      }
    }
  }
  return [...visited];
}

export function parseAnonymousSymbol(
  symbol: string | null,
): { kind: "plain" | "complexity"; line: number } | null {
  if (!symbol) {
    return null;
  }
  const match = /^<anonymous@(\d+)>(:complexity)?$/.exec(symbol);
  if (!match) {
    return null;
  }
  return {
    kind: match[2] ? "complexity" : "plain",
    line: Number(match[1]),
  };
}

export function applyTargetMapping(
  target: string | null,
  mappings: Array<{ from: string; to: string }>,
): string | null {
  if (!target) {
    return target;
  }
  if (target.includes(",")) {
    return target
      .split(",")
      .map((part) => applyPathMapping(part, mappings))
      .join(",");
  }
  return applyPathMapping(target, mappings);
}

function remapFingerprint(
  fingerprint: string,
  rule: string,
  file: string,
  mappings: Array<{ from: string; to: string }>,
): string {
  const prefix = `${rule}|${file}|`;
  const rest = fingerprint.startsWith(prefix) ? fingerprint.slice(prefix.length) : fingerprint.split("|").slice(2).join("|");
  const mappedFile = applyPathMapping(file, mappings);
  const mappedRest = applyTargetMapping(rest, mappings) ?? rest;
  return `${rule}|${mappedFile}|${mappedRest}`;
}

export function remapBaselineViolation(
  entry: BaselineViolation,
  mappings: Array<{ from: string; to: string }>,
): BaselineViolation {
  const file = applyPathMapping(entry.file, mappings);
  const target = applyTargetMapping(entry.target, mappings);
  return {
    ...entry,
    file,
    target,
    fingerprint: remapFingerprint(entry.fingerprint, entry.rule, entry.file, mappings),
  };
}

export function remapBaselineMetric(
  entry: BaselineMetric,
  mappings: Array<{ from: string; to: string }>,
): BaselineMetric {
  const file = applyPathMapping(entry.file, mappings);
  return {
    ...entry,
    file,
    fingerprint: remapFingerprint(entry.fingerprint, entry.rule, entry.file, mappings),
  };
}

export function applyBaselinePathMappings(baseline: ArchitectureBaseline): ArchitectureBaseline {
  const mappings = baseline.pathMappings ?? [];
  if (mappings.length === 0) {
    return baseline;
  }
  return {
    ...baseline,
    violations: baseline.violations.map((entry) => remapBaselineViolation(entry, mappings)),
    metrics: baseline.metrics.map((entry) => remapBaselineMetric(entry, mappings)),
    resolved: baseline.resolved.map((entry) => remapBaselineViolation(entry, mappings)),
  };
}

export type BaselineComparison = {
  accepted: Diagnostic[];
  introduced: Diagnostic[];
  stale: BaselineViolation[];
  metricRegressions: Diagnostic[];
};

export function compareWithBaseline(
  diagnostics: Diagnostic[],
  baseline: ArchitectureBaseline,
  rulePrefix?: string,
): BaselineComparison {
  const mappedBaseline = applyBaselinePathMappings(baseline);
  const current = diagnostics;
  const relevantViolations = rulePrefix
    ? mappedBaseline.violations.filter((entry) => entry.rule.startsWith(rulePrefix))
    : mappedBaseline.violations;
  const relevantResolved = rulePrefix
    ? mappedBaseline.resolved.filter((entry) => entry.rule.startsWith(rulePrefix))
    : mappedBaseline.resolved;
  const relevantMetrics = rulePrefix
    ? mappedBaseline.metrics.filter((entry) => entry.rule.startsWith(rulePrefix))
    : mappedBaseline.metrics;
  const baselineByFingerprint = new Map(relevantViolations.map((entry) => [entry.fingerprint, entry]));
  const resolved = new Set(relevantResolved.map((entry) => entry.fingerprint));
  const metricByFingerprint = new Map(relevantMetrics.map((entry) => [entry.fingerprint, entry]));
  const consumedAnonymousMetrics = new Set<string>();
  const currentFingerprints = new Set(current.map((diagnostic) => fingerprint(diagnostic)));
  for (const key of currentFingerprints) {
    if (metricByFingerprint.has(key)) {
      consumedAnonymousMetrics.add(key);
    }
  }
  const seen = new Set<string>();
  const accepted: Diagnostic[] = [];
  const introduced: Diagnostic[] = [];
  const metricRegressions: Diagnostic[] = [];

  for (const diagnostic of current) {
    const key = fingerprint(diagnostic);
    seen.add(key);

    if (typeof diagnostic.metric === "number") {
      let recorded = metricByFingerprint.get(key);
      if (!recorded) {
        const anon = parseAnonymousSymbol(diagnostic.symbol);
        if (anon) {
          const candidates = relevantMetrics
            .filter((entry) => {
              if (consumedAnonymousMetrics.has(entry.fingerprint)) return false;
              if (entry.file !== diagnostic.file || entry.rule !== diagnostic.rule) return false;
              const entryAnon = parseAnonymousSymbol(entry.symbol);
              return entryAnon?.kind === anon.kind;
            })
            .sort((left, right) => {
              const leftLine = parseAnonymousSymbol(left.symbol)?.line ?? 0;
              const rightLine = parseAnonymousSymbol(right.symbol)?.line ?? 0;
              return Math.abs(leftLine - anon.line) - Math.abs(rightLine - anon.line);
            });
          if (candidates[0]) {
            recorded = candidates[0];
            consumedAnonymousMetrics.add(recorded.fingerprint);
          }
        }
      }
      if (recorded) {
        if (diagnostic.metric > recorded.ceiling) {
          metricRegressions.push({
            ...diagnostic,
            reason: `${diagnostic.reason} Metric grew from ${recorded.ceiling} to ${diagnostic.metric}.`,
          });
        } else {
          accepted.push(diagnostic);
        }
        continue;
      }
    }

    if (baselineByFingerprint.has(key)) {
      accepted.push(diagnostic);
      continue;
    }

    if (resolved.has(key)) {
      introduced.push({
        ...diagnostic,
        reason: `${diagnostic.reason} This previously resolved violation was reintroduced.`,
      });
      continue;
    }

    introduced.push(diagnostic);
  }

  const stale = relevantViolations.filter((entry) => !seen.has(entry.fingerprint));
  return { accepted, introduced, stale, metricRegressions };
}

export function baselineFromDiagnostics(
  diagnostics: Diagnostic[],
  sourceCommit: string,
): ArchitectureBaseline {
  const violations: BaselineViolation[] = [];
  const metrics: BaselineMetric[] = [];

  for (const diagnostic of diagnostics) {
    const key = fingerprint(diagnostic);
    if (typeof diagnostic.metric === "number") {
      metrics.push({
        fingerprint: key,
        rule: diagnostic.rule,
        file: diagnostic.file,
        symbol: diagnostic.symbol,
        ceiling: diagnostic.metric,
      });
    }
    violations.push({
      fingerprint: key,
      rule: diagnostic.rule,
      file: diagnostic.file,
      target: diagnostic.target,
      symbol: diagnostic.symbol,
    });
  }

  violations.sort((left, right) => left.fingerprint.localeCompare(right.fingerprint));
  metrics.sort((left, right) => left.fingerprint.localeCompare(right.fingerprint));

  return {
    version: 1,
    sourceCommit,
    generatedFrom: "Phase 0 repository state at 239e4bac79959ff7fdc9e994d94e4faabe65211f",
    pathMappings: [],
    violations,
    metrics,
    resolved: [],
  };
}
