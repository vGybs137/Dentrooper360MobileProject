import assert from "node:assert/strict";
import test from "node:test";
import { compareWithBaseline, type ArchitectureBaseline } from "../lib/baseline.mts";
import {
  compareBaselineIntegrity,
  compareEslintBaselineIntegrity,
  type EslintBaseline,
} from "../lib/baseline-integrity.mts";
import { fingerprint } from "../lib/diagnostics.mts";

function baseline(partial: Partial<ArchitectureBaseline> = {}): ArchitectureBaseline {
  return {
    version: 1,
    sourceCommit: "fixture",
    generatedFrom: "fixture",
    pathMappings: [],
    violations: [],
    metrics: [],
    resolved: [],
    ...partial,
  };
}

const previousViolation = {
  fingerprint: "ARCH-LAYER|src/tokens/index.ts|src/helpers/ui/cn.ts",
  rule: "ARCH-LAYER",
  file: "src/tokens/index.ts",
  target: "src/helpers/ui/cn.ts",
  symbol: "@/helpers/ui/cn",
};

const previousMetric = {
  fingerprint: "RESP-NCLOC|src/tokens/index.ts|ncloc",
  rule: "RESP-NCLOC",
  file: "src/tokens/index.ts",
  symbol: "ncloc",
  ceiling: 40,
};

const previousResolved = {
  fingerprint: "NAME-GENERIC-FILE|src/shared/utils.ts|utils",
  rule: "NAME-GENERIC-FILE",
  file: "src/shared/utils.ts",
  target: "utils",
  symbol: "utils",
};

test("path relocation preserves accepted violation history", () => {
  const previous = baseline({
    violations: [previousViolation],
    metrics: [previousMetric],
  });
  const current = baseline({
    pathMappings: [
      { from: "src/tokens/index.ts", to: "src/design-system/tokens/index.ts" },
      { from: "src/helpers/ui/cn.ts", to: "src/shared/utils/cn.ts" },
    ],
    violations: [
      {
        fingerprint: "ARCH-LAYER|src/design-system/tokens/index.ts|src/shared/utils/cn.ts",
        rule: "ARCH-LAYER",
        file: "src/design-system/tokens/index.ts",
        target: "src/shared/utils/cn.ts",
        symbol: "@/helpers/ui/cn",
      },
    ],
    metrics: [
      {
        fingerprint: "RESP-NCLOC|src/design-system/tokens/index.ts|ncloc",
        rule: "RESP-NCLOC",
        file: "src/design-system/tokens/index.ts",
        symbol: "ncloc",
        ceiling: 40,
      },
    ],
  });

  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(integrity.findings.length, 0);
  assert.equal(integrity.relocated > 0, true);

  const diagnostic = {
    rule: "ARCH-LAYER",
    severity: "error" as const,
    file: "src/design-system/tokens/index.ts",
    line: 1,
    target: "src/shared/utils/cn.ts",
    symbol: "@/helpers/ui/cn",
    reason: "layer",
  };
  const comparison = compareWithBaseline([diagnostic], current);
  assert.equal(comparison.introduced.length, 0);
  assert.equal(comparison.accepted.length, 1);
  assert.equal(comparison.stale.length, 0);
});

test("resolved violation removal is accepted when history is preserved", () => {
  const previous = baseline({
    violations: [previousViolation],
    resolved: [previousResolved],
  });
  const current = baseline({
    violations: [],
    resolved: [previousResolved, previousViolation],
  });
  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(integrity.findings.length, 0);
  assert.equal(integrity.resolvedRemoved, 1);
});

test("metric ceiling reduction is accepted", () => {
  const previous = baseline({ metrics: [previousMetric] });
  const current = baseline({
    metrics: [{ ...previousMetric, ceiling: 32 }],
  });
  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(integrity.findings.length, 0);
  assert.equal(integrity.ceilingReductions, 1);
});

test("unauthorized accepted violation addition is rejected", () => {
  const previous = baseline({ violations: [previousViolation] });
  const current = baseline({
    violations: [
      previousViolation,
      {
        fingerprint: "ARCH-LAYER|src/design-system/index.ts|src/core/security/index.ts",
        rule: "ARCH-LAYER",
        file: "src/design-system/index.ts",
        target: "src/core/security/index.ts",
        symbol: "@/security",
      },
    ],
  });
  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(integrity.findings.some((finding) => finding.kind === "unauthorized-violation-addition"), true);
});

test("unauthorized metric ceiling increase is rejected", () => {
  const previous = baseline({ metrics: [previousMetric] });
  const current = baseline({
    metrics: [{ ...previousMetric, ceiling: 80 }],
  });
  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(integrity.findings.some((finding) => finding.kind === "unauthorized-metric-increase"), true);
});

test("unauthorized resolved history removal is rejected", () => {
  const previous = baseline({ resolved: [previousResolved] });
  const current = baseline({ resolved: [] });
  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(
    integrity.findings.some((finding) => finding.kind === "unauthorized-resolved-history-removal"),
    true,
  );
});

test("relocating a file does not treat the old fingerprint as a new violation", () => {
  const diagnostic = {
    rule: "NAME-GENERIC-FILE",
    severity: "error" as const,
    file: "src/design-system/tokens/index.ts",
    line: null,
    target: "utils",
    symbol: "utils",
    reason: "generic",
  };
  const current = baseline({
    pathMappings: [{ from: "src/tokens/index.ts", to: "src/design-system/tokens/index.ts" }],
    violations: [
      {
        fingerprint: "NAME-GENERIC-FILE|src/tokens/index.ts|utils",
        rule: "NAME-GENERIC-FILE",
        file: "src/tokens/index.ts",
        target: "utils",
        symbol: "utils",
      },
    ],
  });
  const comparison = compareWithBaseline([diagnostic], current);
  assert.equal(comparison.introduced.length, 0);
  assert.equal(fingerprint(diagnostic), "NAME-GENERIC-FILE|src/design-system/tokens/index.ts|utils");
});

test("ESLint relocation is accepted and unauthorized ESLint additions are rejected", () => {
  const previous: EslintBaseline = {
    version: 1,
    diagnostics: [
      {
        file: "src/i18n/index.ts",
        severity: "warning",
        ruleId: "import/no-named-as-default-member",
        message: "Caution",
        source: "import i18n from \"i18next\";",
        fatal: false,
        suppressed: false,
        count: 1,
      },
    ],
  };
  const relocated: EslintBaseline = {
    version: 1,
    diagnostics: [
      {
        ...previous.diagnostics[0],
        file: "src/localization/index.ts",
      },
    ],
  };
  const accepted = compareEslintBaselineIntegrity(previous, relocated, [
    { from: "src/i18n/index.ts", to: "src/localization/index.ts" },
  ]);
  assert.equal(accepted.findings.length, 0);
  assert.equal(accepted.relocated, 1);

  const expanded: EslintBaseline = {
    version: 1,
    diagnostics: [
      ...previous.diagnostics,
      {
        file: "src/app/index.tsx",
        severity: "error",
        ruleId: "react-hooks/rules-of-hooks",
        message: "new",
        source: "useNativeColors()",
        fatal: false,
        suppressed: false,
        count: 1,
      },
    ],
  };
  const rejected = compareEslintBaselineIntegrity(previous, expanded, []);
  assert.equal(rejected.findings.some((finding) => finding.kind === "unauthorized-violation-addition"), true);

  const unsuppressedRejected = compareEslintBaselineIntegrity(previous, previous, [], {
    forbidUnsuppressed: true,
  });
  assert.equal(
    unsuppressedRejected.findings.some((finding) =>
      finding.detail.includes("Active unsuppressed ESLint baseline allowances are retired"),
    ),
    true,
  );
});

test("multi-hop and one-to-many file split pathMappings preserve metric ratchets without raising ceilings", () => {
  const previous = baseline({
    metrics: [
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/hooks/useWatermelon.ts|useObservedQuery",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/hooks/useWatermelon.ts",
        symbol: "useObservedQuery",
        ceiling: 75,
      },
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/hooks/useWatermelon.ts|useObservedRecord",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/hooks/useWatermelon.ts",
        symbol: "useObservedRecord",
        ceiling: 67,
      },
    ],
  });
  const current = baseline({
    pathMappings: [
      { from: "src/hooks/useWatermelon.ts", to: "src/core/database/query/useObservedQuery.ts" },
      { from: "src/hooks/useWatermelon.ts", to: "src/core/database/query/useObservedRecord.ts" },
    ],
    metrics: [
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/core/database/query/useObservedQuery.ts|useObservedQuery",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/core/database/query/useObservedQuery.ts",
        symbol: "useObservedQuery",
        ceiling: 73,
      },
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/core/database/query/useObservedRecord.ts|useObservedRecord",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/core/database/query/useObservedRecord.ts",
        symbol: "useObservedRecord",
        ceiling: 65,
      },
    ],
  });

  const integrity = compareBaselineIntegrity(previous, current);
  assert.equal(integrity.findings.length, 0);
  assert.equal(integrity.ceilingReductions, 2);
});

test("anonymous callback line shifts preserve 1-to-1 metric ceilings and reject growth or extra callbacks", () => {
  const previous = baseline({
    metrics: [
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/bootstrap/Provider.tsx|<anonymous@120>",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/bootstrap/Provider.tsx",
        symbol: "<anonymous@120>",
        ceiling: 70,
      },
    ],
  });

  const shifted = baseline({
    metrics: [
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/bootstrap/Provider.tsx|<anonymous@126>",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/bootstrap/Provider.tsx",
        symbol: "<anonymous@126>",
        ceiling: 68,
      },
    ],
  });
  assert.equal(compareBaselineIntegrity(previous, shifted).findings.length, 0);

  const grown = baseline({
    metrics: [
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/bootstrap/Provider.tsx|<anonymous@126>",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/bootstrap/Provider.tsx",
        symbol: "<anonymous@126>",
        ceiling: 75,
      },
    ],
  });
  assert.equal(
    compareBaselineIntegrity(previous, grown).findings.some((item) => item.kind === "unauthorized-metric-increase"),
    true,
  );

  const duplicated = baseline({
    metrics: [
      ...shifted.metrics,
      {
        fingerprint: "RESP-FUNCTION-LENGTH|src/bootstrap/Provider.tsx|<anonymous@210>",
        rule: "RESP-FUNCTION-LENGTH",
        file: "src/bootstrap/Provider.tsx",
        symbol: "<anonymous@210>",
        ceiling: 65,
      },
    ],
  });
  assert.equal(
    compareBaselineIntegrity(previous, duplicated).findings.some((item) => item.kind === "unauthorized-metric-addition"),
    true,
  );
});
