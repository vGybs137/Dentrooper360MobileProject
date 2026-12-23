import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import test from "node:test";
import { fileURLToPath } from "node:url";
import {
  evaluateNpmAuditExecution,
  validatePolicyAgainstLockfile,
  type AuditExceptionPolicy,
  type AuditExceptionRecord,
  type NpmAuditCommandExecution,
  type NpmLockfile,
} from "../lib/npm-audit-policy.mts";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../../..");

function makeApprovedException(
  overrides: Partial<AuditExceptionRecord> = {},
): AuditExceptionRecord {
  return {
    ghsaId: "GHSA-qr28-fpjm-wq7f",
    packageName: "decode-uri-component",
    installedVersion: "0.2.2",
    dependencyChains: [
      "dentrooper360 -> expo-router@57.0.32 -> query-string@7.1.3 -> decode-uri-component@0.2.2",
    ],
    severity: "high",
    enforcedExposure: {
      isDirect: false,
      inProductionDependencies: true,
      allowedNodePaths: ["node_modules/decode-uri-component"],
      allowedPropagatedPackages: {
        "query-string": {
          version: "7.1.3",
          isDirect: false,
          inProductionDependencies: true,
          nodePaths: ["node_modules/query-string"],
        },
        "expo-router": {
          version: "57.0.32",
          isDirect: true,
          inProductionDependencies: true,
          nodePaths: ["node_modules/expo-router"],
        },
      },
      allowedDependencyEdges: [
        { from: "node_modules/query-string", to: "node_modules/decode-uri-component" },
        { from: "node_modules/expo-router", to: "node_modules/query-string" },
        { from: "", to: "node_modules/expo-router" },
      ],
    },
    manualVerificationEvidence: {
      bundledInProductionApp: true,
      runtimeReachable: false,
      executionPlanes: ["mobile-runtime"],
      evidenceDate: "2026-12-22",
      verificationMethod: "Hermes sourcemap check and Expo Router deep-link execution trace.",
      verificationSummary: "Verified uninvoked in active Expo Router linking pipeline.",
      reassessmentTriggers: [
        "Any version, path, directness, consumer, or production exposure change.",
      ],
    },
    remediationUnavailableReason: "ESM break in query-string@7.1.3 under Expo SDK 57.",
    compensatingControls: ["WHATWG URLSearchParams used in fork/getStateFromPath."],
    approval: {
      status: "approved",
      approved: true,
      approvedBy: "maintainer@dentrooper360",
      approvedOn: "2026-12-22",
      decisionReference: "DEC-DEP-03",
    },
    reviewedOn: "2026-12-22",
    expiresOn: "2027-01-21",
    removalCondition: "Remove upon Expo SDK 58 migration.",
    ...overrides,
  };
}

function makeLockfile(extraPackages: NpmLockfile["packages"] = {}): NpmLockfile {
  return {
    lockfileVersion: 3,
    packages: {
      "": {
        version: "1.0.0",
        dependencies: {
          "expo-router": "~57.0.32",
        },
      },
      "node_modules/decode-uri-component": {
        version: "0.2.2",
      },
      "node_modules/query-string": {
        version: "7.1.3",
        dependencies: {
          "decode-uri-component": "^0.2.2",
        },
      },
      "node_modules/expo-router": {
        version: "57.0.32",
        dependencies: {
          "query-string": "^7.1.3",
        },
      },
      ...extraPackages,
    },
  };
}

function makeAuditExecution(
  vulnerabilities: Record<string, unknown>,
  status = Object.keys(vulnerabilities).length > 0 ? 1 : 0,
): NpmAuditCommandExecution {
  const counts = { info: 0, low: 0, moderate: 0, high: 0, critical: 0, total: 0 };
  for (const v of Object.values(vulnerabilities) as Array<{ severity: keyof typeof counts }>) {
    if (v && typeof v.severity === "string" && v.severity in counts) {
      counts[v.severity] += 1;
    }
    counts.total += 1;
  }
  return {
    status,
    signal: null,
    stdout: JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities,
      metadata: { vulnerabilities: counts },
    }),
    stderr: "",
  };
}

function sampleRouterChainReport() {
  return {
    "decode-uri-component": {
      name: "decode-uri-component",
      severity: "high",
      isDirect: false,
      via: [
        {
          source: 1001,
          name: "decode-uri-component",
          title: "Quadratic replacement DoS",
          url: "https://github.com/advisories/GHSA-qr28-fpjm-wq7f",
          severity: "high",
          range: "<=0.5.0",
        },
      ],
      nodes: ["node_modules/decode-uri-component"],
    },
    "query-string": {
      name: "query-string",
      severity: "high",
      isDirect: false,
      via: ["decode-uri-component"],
      nodes: ["node_modules/query-string"],
    },
    "expo-router": {
      name: "expo-router",
      severity: "high",
      isDirect: true,
      via: ["query-string"],
      nodes: ["node_modules/expo-router"],
    },
  };
}

function buildRepositoryCurrentReport(): Record<string, unknown> {
  return {
    "decode-uri-component": {
      name: "decode-uri-component",
      severity: "high",
      isDirect: false,
      via: [
        {
          source: 1147955,
          name: "decode-uri-component",
          dependency: "decode-uri-component",
          title: "Exponential decoding DoS",
          url: "https://github.com/advisories/GHSA-vcc3-ghjq-m6fr",
          severity: "moderate",
          range: "<=0.4.2",
        },
        {
          source: 1243857,
          name: "decode-uri-component",
          dependency: "decode-uri-component",
          title: "Quadratic replacement DoS",
          url: "https://github.com/advisories/GHSA-qr28-fpjm-wq7f",
          severity: "high",
          range: "<=0.5.0",
        },
      ],
      nodes: ["node_modules/decode-uri-component"],
    },
    "query-string": {
      name: "query-string",
      severity: "high",
      isDirect: false,
      via: ["decode-uri-component"],
      nodes: ["node_modules/query-string"],
    },
    "expo-router": {
      name: "expo-router",
      severity: "high",
      isDirect: true,
      via: ["query-string"],
      nodes: ["node_modules/expo-router"],
    },
    "css-what": {
      name: "css-what",
      severity: "moderate",
      isDirect: false,
      via: [
        {
          source: 1252497,
          name: "css-what",
          dependency: "css-what",
          title: "Selector delimiter injection",
          url: "https://github.com/advisories/GHSA-4x64-245j-54h4",
          severity: "moderate",
          range: ">=3.0.0 <8.1.0",
        },
        {
          source: 1252498,
          name: "css-what",
          dependency: "css-what",
          title: "Deep selector stack overflow",
          url: "https://github.com/advisories/GHSA-2xp8-p559-r942",
          severity: "moderate",
          range: ">=2.0.0 <8.1.0",
        },
        {
          source: 1252499,
          name: "css-what",
          dependency: "css-what",
          title: "AST serialization stack exhaustion",
          url: "https://github.com/advisories/GHSA-9j36-46c5-8qff",
          severity: "moderate",
          range: ">=3.0.0 <8.1.0",
        },
      ],
      nodes: ["node_modules/css-what"],
    },
    "css-select": {
      name: "css-select",
      severity: "moderate",
      isDirect: false,
      via: ["css-what"],
      nodes: ["node_modules/css-select"],
    },
    "react-native-svg": {
      name: "react-native-svg",
      severity: "moderate",
      isDirect: true,
      via: ["css-select"],
      nodes: ["node_modules/react-native-svg"],
    },
    plist: {
      name: "plist",
      severity: "high",
      isDirect: false,
      via: [
        {
          source: 1253785,
          name: "plist",
          dependency: "plist",
          title: "Uncontrolled recursion in binary plist parser",
          url: "https://github.com/advisories/GHSA-rwwr-mcmf-whxp",
          severity: "high",
          range: "<5.0.1",
        },
      ],
      nodes: ["node_modules/plist"],
    },
    "simple-plist": {
      name: "simple-plist",
      severity: "high",
      isDirect: false,
      via: ["plist"],
      nodes: ["node_modules/simple-plist"],
    },
    xcode: {
      name: "xcode",
      severity: "high",
      isDirect: false,
      via: ["simple-plist"],
      nodes: ["node_modules/xcode"],
    },
    "@expo/config-plugins": {
      name: "@expo/config-plugins",
      severity: "high",
      isDirect: false,
      via: ["xcode"],
      nodes: ["node_modules/@expo/config-plugins"],
    },
    "@expo/config": {
      name: "@expo/config",
      severity: "high",
      isDirect: false,
      via: ["@expo/config-plugins"],
      nodes: ["node_modules/@expo/config"],
    },
    "@expo/inline-modules": {
      name: "@expo/inline-modules",
      severity: "high",
      isDirect: false,
      via: ["@expo/config-plugins"],
      nodes: ["node_modules/@expo/inline-modules"],
    },
    "@expo/local-build-cache-provider": {
      name: "@expo/local-build-cache-provider",
      severity: "high",
      isDirect: false,
      via: ["@expo/config"],
      nodes: ["node_modules/@expo/local-build-cache-provider"],
    },
    "@expo/metro-config": {
      name: "@expo/metro-config",
      severity: "high",
      isDirect: false,
      via: ["@expo/config"],
      nodes: ["node_modules/@expo/metro-config"],
    },
    "@expo/prebuild-config": {
      name: "@expo/prebuild-config",
      severity: "high",
      isDirect: false,
      via: ["@expo/config", "@expo/config-plugins"],
      nodes: ["node_modules/@expo/prebuild-config"],
    },
    "@expo/cli": {
      name: "@expo/cli",
      severity: "high",
      isDirect: false,
      via: [
        "@expo/config",
        "@expo/config-plugins",
        "@expo/inline-modules",
        "@expo/metro-config",
        "@expo/prebuild-config",
      ],
      nodes: ["node_modules/expo/node_modules/@expo/cli"],
    },
    expo: {
      name: "expo",
      severity: "high",
      isDirect: true,
      via: [
        "@expo/cli",
        "@expo/config",
        "@expo/config-plugins",
        "@expo/local-build-cache-provider",
        "@expo/metro-config",
      ],
      nodes: ["node_modules/expo"],
    },
    "expo-splash-screen": {
      name: "expo-splash-screen",
      severity: "high",
      isDirect: true,
      via: ["@expo/config-plugins"],
      nodes: ["node_modules/expo-splash-screen"],
    },
  };
}

test("positive: zero-vulnerability full and production audit reports pass with empty exceptions", () => {
  const policy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [],
  };
  const result = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 0),
    prodAudit: makeAuditExecution({}, 0),
    rawPolicy: policy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(result.passed, true);
  assert.deepEqual(result.violations, []);
});

test("positive: approved, version-pinned, graph-matched, non-expired exception covers root and propagated chain", () => {
  const policy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [makeApprovedException()],
  };
  const report = sampleRouterChainReport();
  const result = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: policy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2027-01-15",
  });
  assert.equal(result.passed, true);
  assert.equal(result.summary.matchedApprovedExceptions.length, 1);
  assert.deepEqual(result.violations, []);
});

test("positive: legitimate dev-only exception passes when present in full report and absent from production report", () => {
  const devLockfile: NpmLockfile = {
    lockfileVersion: 3,
    packages: {
      "": {
        version: "1.0.0",
        devDependencies: {
          "eslint-plugin-demo": "1.0.0",
        },
      },
      "node_modules/eslint-plugin-demo": {
        version: "1.0.0",
        dev: true,
        dependencies: {
          "dev-glob-helper": "2.0.0",
        },
      },
      "node_modules/dev-glob-helper": {
        version: "2.0.0",
        dev: true,
      },
    },
  };
  const devFullReport = {
    "dev-glob-helper": {
      name: "dev-glob-helper",
      severity: "moderate",
      isDirect: false,
      via: [
        {
          source: 3001,
          name: "dev-glob-helper",
          title: "Dev-only ReDoS",
          url: "https://github.com/advisories/GHSA-dddd-eeee-ffff",
          severity: "moderate",
          range: "<3.0.0",
        },
      ],
      nodes: ["node_modules/dev-glob-helper"],
    },
    "eslint-plugin-demo": {
      name: "eslint-plugin-demo",
      severity: "moderate",
      isDirect: true,
      via: ["dev-glob-helper"],
      nodes: ["node_modules/eslint-plugin-demo"],
    },
  };
  const devExc = makeApprovedException({
    ghsaId: "GHSA-dddd-eeee-ffff",
    packageName: "dev-glob-helper",
    installedVersion: "2.0.0",
    dependencyChains: ["dentrooper360 -> eslint-plugin-demo@1.0.0 -> dev-glob-helper@2.0.0"],
    severity: "moderate",
    enforcedExposure: {
      isDirect: false,
      inProductionDependencies: false,
      allowedNodePaths: ["node_modules/dev-glob-helper"],
      allowedPropagatedPackages: {
        "eslint-plugin-demo": {
          version: "1.0.0",
          isDirect: true,
          inProductionDependencies: false,
          nodePaths: ["node_modules/eslint-plugin-demo"],
        },
      },
      allowedDependencyEdges: [
        { from: "node_modules/eslint-plugin-demo", to: "node_modules/dev-glob-helper" },
        { from: "", to: "node_modules/eslint-plugin-demo" },
      ],
    },
  });

  const res = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(devFullReport, 1),
    prodAudit: makeAuditExecution({}, 0),
    rawPolicy: { version: 1, maxExceptionWindowDays: 30, exceptions: [devExc] },
    rawLockfile: devLockfile,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(res.passed, true);
  assert.deepEqual(res.violations, []);
});

test("DEP-001 negative: zero-vulnerability full report with unapproved advisory in production report fails closed", () => {
  const proposedPolicy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [
      makeApprovedException({
        approval: {
          status: "proposed",
          approved: false,
          approvedBy: null,
          approvedOn: null,
          decisionReference: "DEC-DEP-03 pending",
        },
      }),
    ],
  };

  // Scenario A: production report contains an advisory covered only by a proposed/unapproved exception.
  const unapprovedProdOnly = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 0),
    prodAudit: makeAuditExecution(sampleRouterChainReport(), 1),
    rawPolicy: proposedPolicy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(unapprovedProdOnly.passed, false);
  assert.ok(unapprovedProdOnly.violations.some((v) => v.rule === "AUDIT-EXCEPTION-UNAPPROVED"));
  assert.ok(unapprovedProdOnly.violations.some((v) => v.rule === "AUDIT-REPORT-INCONSISTENT"));

  // Scenario B: production report contains an unexempted advisory with empty policy.
  const unexemptedProdOnly = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 0),
    prodAudit: makeAuditExecution(sampleRouterChainReport(), 1),
    rawPolicy: { version: 1, maxExceptionWindowDays: 30, exceptions: [] },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(unexemptedProdOnly.passed, false);
  assert.ok(unexemptedProdOnly.violations.some((v) => v.rule === "AUDIT-UNEXEMPTED-ADVISORY"));
  assert.ok(unexemptedProdOnly.violations.some((v) => v.rule === "AUDIT-REPORT-INCONSISTENT"));

  // Scenario C: full report contains a production root advisory omitted by the production report.
  const omittedInProd = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(sampleRouterChainReport(), 1),
    prodAudit: makeAuditExecution({}, 0),
    rawPolicy: { version: 1, maxExceptionWindowDays: 30, exceptions: [makeApprovedException()] },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(omittedInProd.passed, false);
  assert.ok(omittedInProd.violations.some((v) => v.rule === "AUDIT-REPORT-INCONSISTENT"));
});

test("negative: unapproved/proposed exception record fails with AUDIT-EXCEPTION-UNAPPROVED", () => {
  const policy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [
      makeApprovedException({
        approval: {
          status: "proposed",
          approved: false,
          approvedBy: null,
          approvedOn: null,
          decisionReference: "DEC-DEP-03 pending",
        },
      }),
    ],
  };
  const report = sampleRouterChainReport();
  const result = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: policy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(result.passed, false);
  assert.ok(result.violations.some((v) => v.rule === "AUDIT-EXCEPTION-UNAPPROVED"));
});

test("negative: new or unexempted GHSA advisory fails with AUDIT-UNEXEMPTED-ADVISORY", () => {
  const policy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [makeApprovedException()],
  };
  const report = {
    ...sampleRouterChainReport(),
    axios: {
      name: "axios",
      severity: "high",
      isDirect: true,
      via: [
        {
          source: 2002,
          name: "axios",
          title: "New unreviewed advisory",
          url: "https://github.com/advisories/GHSA-aaaa-bbbb-cccc",
          severity: "high",
          range: "<1.99.0",
        },
      ],
      nodes: ["node_modules/axios"],
    },
  };
  const lockfile = makeLockfile({
    "": {
      version: "1.0.0",
      dependencies: {
        "expo-router": "~57.0.32",
        axios: "^1.22.0",
      },
    },
    "node_modules/axios": { version: "1.22.0" },
  });
  const result = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: policy,
    rawLockfile: lockfile,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(result.passed, false);
  assert.ok(
    result.violations.some(
      (v) => v.rule === "AUDIT-UNEXEMPTED-ADVISORY" && v.target.includes("GHSA-aaaa-bbbb-cccc"),
    ),
  );
});

test("negative: unreviewed installed version on root or propagated package fails with AUDIT-UNREVIEWED-VERSION", () => {
  const policy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [makeApprovedException()],
  };
  const report = sampleRouterChainReport();

  const rootDrift = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: policy,
    rawLockfile: makeLockfile({
      "node_modules/decode-uri-component": { version: "0.2.1" },
    }),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(rootDrift.passed, false);
  assert.ok(rootDrift.violations.some((v) => v.rule === "AUDIT-UNREVIEWED-VERSION"));

  const wrapperDrift = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: policy,
    rawLockfile: makeLockfile({
      "node_modules/expo-router": {
        version: "57.0.33",
        dependencies: { "query-string": "^7.1.3" },
      },
    }),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(wrapperDrift.passed, false);
  assert.ok(wrapperDrift.violations.some((v) => v.rule === "AUDIT-UNREVIEWED-VERSION"));
});

test("DEP-002 negative: transitive-to-direct dependency change fails with AUDIT-UNEXPECTED-EXPOSURE", () => {
  const policy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [makeApprovedException()],
  };
  const report = sampleRouterChainReport();

  // Case 1: decode-uri-component added directly to root dependencies in package-lock.json even if audit report keeps isDirect=false.
  const directLockfile = makeLockfile({
    "": {
      version: "1.0.0",
      dependencies: {
        "expo-router": "~57.0.32",
        "decode-uri-component": "0.2.2",
      },
    },
  });
  const res = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: policy,
    rawLockfile: directLockfile,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(res.passed, false);
  assert.ok(
    res.violations.some(
      (v) =>
        v.rule === "AUDIT-UNEXPECTED-EXPOSURE" &&
        (v.message.includes("Transitive-to-direct") || v.message.includes("isDirect")),
    ),
  );
});

test("DEP-002 negative: new lockfile consumer, unreviewed chain, unexpected propagated path, and prod exposure drift fail closed", () => {
  const basePolicy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [makeApprovedException()],
  };
  const report = sampleRouterChainReport();

  // 1. New lockfile consumer of decode-uri-component (even when absent from npm audit output!).
  const lockWithHiddenConsumer = makeLockfile({
    "": {
      version: "1.0.0",
      dependencies: {
        "expo-router": "~57.0.32",
        "custom-url-helper": "1.0.0",
      },
    },
    "node_modules/custom-url-helper": {
      version: "1.0.0",
      dependencies: {
        "decode-uri-component": "^0.2.2",
      },
    },
  });
  const hiddenConsumerRes = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: basePolicy,
    rawLockfile: lockWithHiddenConsumer,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(hiddenConsumerRes.passed, false);
  assert.ok(
    hiddenConsumerRes.violations.some(
      (v) =>
        v.rule === "AUDIT-UNEXPECTED-EXPOSURE" &&
        v.message.includes("node_modules/custom-url-helper -> node_modules/decode-uri-component"),
    ),
  );

  // 2. Unreviewed dependency chain: expo-router adds a direct shortcut edge to decode-uri-component.
  const lockWithUnreviewedShortcut = makeLockfile({
    "node_modules/expo-router": {
      version: "57.0.32",
      dependencies: {
        "query-string": "^7.1.3",
        "decode-uri-component": "^0.2.2",
      },
    },
  });
  const shortcutRes = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: basePolicy,
    rawLockfile: lockWithUnreviewedShortcut,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(shortcutRes.passed, false);
  assert.ok(shortcutRes.violations.some((v) => v.rule === "AUDIT-UNEXPECTED-EXPOSURE"));

  // 3. Unexpected installation path for propagated package query-string.
  const nestedWrapperReport = {
    ...sampleRouterChainReport(),
    "query-string": {
      name: "query-string",
      severity: "high",
      isDirect: false,
      via: ["decode-uri-component"],
      nodes: ["node_modules/expo-router/node_modules/query-string"],
    },
  };
  const nestedWrapperLock: NpmLockfile = {
    lockfileVersion: 3,
    packages: {
      "": {
        version: "1.0.0",
        dependencies: { "expo-router": "~57.0.32" },
      },
      "node_modules/decode-uri-component": { version: "0.2.2" },
      "node_modules/expo-router": {
        version: "57.0.32",
        dependencies: { "query-string": "^7.1.3" },
      },
      "node_modules/expo-router/node_modules/query-string": {
        version: "7.1.3",
        dependencies: { "decode-uri-component": "^0.2.2" },
      },
    },
  };
  const nestedWrapperRes = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(nestedWrapperReport),
    prodAudit: makeAuditExecution(nestedWrapperReport),
    rawPolicy: basePolicy,
    rawLockfile: nestedWrapperLock,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(nestedWrapperRes.passed, false);
  assert.ok(
    nestedWrapperRes.violations.some(
      (v) =>
        v.rule === "AUDIT-UNEXPECTED-EXPOSURE" &&
        v.message.includes("node_modules/expo-router/node_modules/query-string"),
    ),
  );

  // 4. Dev-to-prod exposure drift (reviewed false, actual true).
  const devReviewedExc = makeApprovedException({
    enforcedExposure: {
      ...makeApprovedException().enforcedExposure,
      inProductionDependencies: false,
    },
  });
  const devToProdRes = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: { version: 1, maxExceptionWindowDays: 30, exceptions: [devReviewedExc] },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(devToProdRes.passed, false);
  assert.ok(devToProdRes.violations.some((v) => v.rule === "AUDIT-UNEXPECTED-EXPOSURE"));

  // 5. Prod-to-dev exposure drift (reviewed true, actual false -> requires reassessment).
  const movedToDevLock: NpmLockfile = {
    lockfileVersion: 3,
    packages: {
      "": {
        version: "1.0.0",
        devDependencies: { "expo-router": "~57.0.32" },
      },
      "node_modules/decode-uri-component": { version: "0.2.2", dev: true },
      "node_modules/query-string": {
        version: "7.1.3",
        dev: true,
        dependencies: { "decode-uri-component": "^0.2.2" },
      },
      "node_modules/expo-router": {
        version: "57.0.32",
        dev: true,
        dependencies: { "query-string": "^7.1.3" },
      },
    },
  };
  const prodToDevRes = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report, 1),
    prodAudit: makeAuditExecution({}, 0),
    rawPolicy: basePolicy,
    rawLockfile: movedToDevLock,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(prodToDevRes.passed, false);
  assert.ok(prodToDevRes.violations.some((v) => v.rule === "AUDIT-UNEXPECTED-EXPOSURE"));
});

test("negative: escalated severity fails with AUDIT-SEVERITY-INCREASED", () => {
  const modExc = makeApprovedException({ severity: "moderate" });
  const report = sampleRouterChainReport();
  const result = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: { version: 1, maxExceptionWindowDays: 30, exceptions: [modExc] },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(result.passed, false);
  assert.ok(result.violations.some((v) => v.rule === "AUDIT-SEVERITY-INCREASED"));
});

test("DEP-003 negative: strict report validation rejects invalid via members, malformed advisory objects, invalid severities, and metadata mismatches", () => {
  const emptyPolicy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [],
  };
  const zeroExec = makeAuditExecution({}, 0);

  const malformedPayloads: string[] = [
    "",
    "not-json",
    JSON.stringify({ error: { code: "ENOAUDIT", summary: "Registry unavailable" } }),
    JSON.stringify({ auditReportVersion: 1, vulnerabilities: {} }),
    // Primitive null in via (previously could have been silently ignored by filter).
    JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities: {
        axios: {
          name: "axios",
          severity: "high",
          isDirect: true,
          via: [null],
          nodes: ["node_modules/axios"],
        },
      },
      metadata: { vulnerabilities: { info: 0, low: 0, moderate: 0, high: 1, critical: 0, total: 1 } },
    }),
    // Numeric primitive in via.
    JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities: {
        axios: {
          name: "axios",
          severity: "high",
          isDirect: true,
          via: [1001],
          nodes: ["node_modules/axios"],
        },
      },
      metadata: { vulnerabilities: { info: 0, low: 0, moderate: 0, high: 1, critical: 0, total: 1 } },
    }),
    // Dangling string package name in via.
    JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities: {
        axios: {
          name: "axios",
          severity: "high",
          isDirect: true,
          via: ["nonexistent-child"],
          nodes: ["node_modules/axios"],
        },
      },
      metadata: { vulnerabilities: { info: 0, low: 0, moderate: 0, high: 1, critical: 0, total: 1 } },
    }),
    // Malformed advisory object (missing title & range).
    JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities: {
        axios: {
          name: "axios",
          severity: "high",
          isDirect: true,
          via: [
            {
              source: 1001,
              name: "axios",
              url: "https://github.com/advisories/GHSA-aaaa-bbbb-cccc",
              severity: "high",
            },
          ],
          nodes: ["node_modules/axios"],
        },
      },
      metadata: { vulnerabilities: { info: 0, low: 0, moderate: 0, high: 1, critical: 0, total: 1 } },
    }),
    // Invalid severity value on advisory object.
    JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities: {
        axios: {
          name: "axios",
          severity: "high",
          isDirect: true,
          via: [
            {
              source: 1001,
              name: "axios",
              title: "Bad severity",
              url: "https://github.com/advisories/GHSA-aaaa-bbbb-cccc",
              severity: "severe",
              range: "<2.0.0",
            },
          ],
          nodes: ["node_modules/axios"],
        },
      },
      metadata: { vulnerabilities: { info: 0, low: 0, moderate: 0, high: 1, critical: 0, total: 1 } },
    }),
    // Inconsistent per-severity metadata counts despite matching total=1.
    JSON.stringify({
      auditReportVersion: 2,
      vulnerabilities: {
        axios: {
          name: "axios",
          severity: "high",
          isDirect: true,
          via: [
            {
              source: 1001,
              name: "axios",
              title: "High advisory",
              url: "https://github.com/advisories/GHSA-aaaa-bbbb-cccc",
              severity: "high",
              range: "<2.0.0",
            },
          ],
          nodes: ["node_modules/axios"],
        },
      },
      metadata: { vulnerabilities: { info: 0, low: 1, moderate: 0, high: 0, critical: 0, total: 1 } },
    }),
  ];

  for (const badStdout of malformedPayloads) {
    const fullRes = evaluateNpmAuditExecution({
      fullAudit: { status: 1, signal: null, stdout: badStdout, stderr: "" },
      prodAudit: zeroExec,
      rawPolicy: emptyPolicy,
      rawLockfile: makeLockfile(),
      referenceDateIso: "2026-12-22",
    });
    assert.equal(fullRes.passed, false);
    assert.ok(fullRes.violations.some((v) => v.rule === "AUDIT-MALFORMED-OUTPUT"));

    const prodRes = evaluateNpmAuditExecution({
      fullAudit: zeroExec,
      prodAudit: { status: 1, signal: null, stdout: badStdout, stderr: "" },
      rawPolicy: emptyPolicy,
      rawLockfile: makeLockfile(),
      referenceDateIso: "2026-12-22",
    });
    assert.equal(prodRes.passed, false);
    assert.ok(prodRes.violations.some((v) => v.rule === "AUDIT-MALFORMED-OUTPUT"));
  }
});

test("DEP-004 negative: execution status and report consistency enforced on both full and production audits", () => {
  const emptyPolicy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [],
  };

  // Production audit exiting with code 1 while reporting 0 vulnerabilities must fail.
  const prodExit1ZeroVulns = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 0),
    prodAudit: makeAuditExecution({}, 1),
    rawPolicy: emptyPolicy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(prodExit1ZeroVulns.passed, false);
  assert.ok(
    prodExit1ZeroVulns.violations.some(
      (v) => v.rule === "AUDIT-EXEC-FAILURE" && v.target === "npm audit --omit=dev --json",
    ),
  );

  // Full audit exiting with code 1 while reporting 0 vulnerabilities must fail.
  const fullExit1ZeroVulns = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 1),
    prodAudit: makeAuditExecution({}, 0),
    rawPolicy: emptyPolicy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(fullExit1ZeroVulns.passed, false);
  assert.ok(
    fullExit1ZeroVulns.violations.some(
      (v) => v.rule === "AUDIT-EXEC-FAILURE" && v.target === "npm audit --json",
    ),
  );

  // Production audit exiting with code 0 while reporting vulnerabilities must fail.
  const prodExit0WithVulns = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(sampleRouterChainReport(), 1),
    prodAudit: makeAuditExecution(sampleRouterChainReport(), 0),
    rawPolicy: { version: 1, maxExceptionWindowDays: 30, exceptions: [makeApprovedException()] },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(prodExit0WithVulns.passed, false);
  assert.ok(prodExit0WithVulns.violations.some((v) => v.rule === "AUDIT-EXEC-FAILURE"));

  // Production audit signal / exit code 2 must fail closed.
  const prodSignalErr = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 0),
    prodAudit: { status: null, signal: "SIGTERM", stdout: "", stderr: "terminated" },
    rawPolicy: emptyPolicy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(prodSignalErr.passed, false);
  assert.ok(prodSignalErr.violations.some((v) => v.rule === "AUDIT-EXEC-FAILURE"));
});

test("DEP-005 negative: future-dated reviews/approvals, out-of-order approval dates, expired exceptions, and >30-day windows fail", () => {
  const report = sampleRouterChainReport();

  // 1. Future-dated reviewedOn.
  const futureReview = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: {
      version: 1,
      maxExceptionWindowDays: 30,
      exceptions: [
        makeApprovedException({
          reviewedOn: "2026-12-25",
          expiresOn: "2027-01-24",
          approval: {
            status: "approved",
            approved: true,
            approvedBy: "maintainer@dentrooper360",
            approvedOn: "2026-12-25",
            decisionReference: "DEC-DEP-03",
          },
        }),
      ],
    },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(futureReview.passed, false);
  assert.ok(futureReview.violations.some((v) => v.rule === "AUDIT-POLICY-INVALID"));

  // 2. Future-dated approvedOn.
  const futureApproval = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: {
      version: 1,
      maxExceptionWindowDays: 30,
      exceptions: [
        makeApprovedException({
          approval: {
            status: "approved",
            approved: true,
            approvedBy: "maintainer@dentrooper360",
            approvedOn: "2026-12-23",
            decisionReference: "DEC-DEP-03",
          },
        }),
      ],
    },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(futureApproval.passed, false);
  assert.ok(futureApproval.violations.some((v) => v.rule === "AUDIT-POLICY-INVALID"));

  // 3. approvedOn preceding reviewedOn.
  const approvalBeforeReview = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: {
      version: 1,
      maxExceptionWindowDays: 30,
      exceptions: [
        makeApprovedException({
          reviewedOn: "2026-12-22",
          approval: {
            status: "approved",
            approved: true,
            approvedBy: "maintainer@dentrooper360",
            approvedOn: "2026-12-20",
            decisionReference: "DEC-DEP-03",
          },
        }),
      ],
    },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(approvalBeforeReview.passed, false);
  assert.ok(approvalBeforeReview.violations.some((v) => v.rule === "AUDIT-POLICY-INVALID"));

  // 4. Expired exception.
  const expiredResult = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: {
      version: 1,
      maxExceptionWindowDays: 30,
      exceptions: [makeApprovedException()],
    },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2027-01-22",
  });
  assert.equal(expiredResult.passed, false);
  assert.ok(expiredResult.violations.some((v) => v.rule === "AUDIT-EXCEPTION-EXPIRED"));

  // 5. Window exceeding 30 days.
  const over30DaysResult = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(report),
    prodAudit: makeAuditExecution(report),
    rawPolicy: {
      version: 1,
      maxExceptionWindowDays: 30,
      exceptions: [
        makeApprovedException({
          reviewedOn: "2026-12-22",
          expiresOn: "2027-02-05",
        }),
      ],
    },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(over30DaysResult.passed, false);
  assert.ok(over30DaysResult.violations.some((v) => v.rule === "AUDIT-POLICY-INVALID"));
});

test("DEP-006 negative: obsolete active approved exceptions with no matching advisory in either report fail closed", () => {
  const staleApprovedPolicy: AuditExceptionPolicy = {
    version: 1,
    maxExceptionWindowDays: 30,
    exceptions: [makeApprovedException()],
  };

  const zeroAuditResult = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution({}, 0),
    prodAudit: makeAuditExecution({}, 0),
    rawPolicy: staleApprovedPolicy,
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(zeroAuditResult.passed, false);
  assert.ok(zeroAuditResult.violations.some((v) => v.rule === "AUDIT-EXCEPTION-OBSOLETE"));

  // Also test when one advisory remains active and a second approved exception was resolved.
  const secondResolvedExc = makeApprovedException({
    ghsaId: "GHSA-vcc3-ghjq-m6fr",
    severity: "moderate",
  });
  const partialStaleResult = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(sampleRouterChainReport(), 1),
    prodAudit: makeAuditExecution(sampleRouterChainReport(), 1),
    rawPolicy: {
      version: 1,
      maxExceptionWindowDays: 30,
      exceptions: [makeApprovedException(), secondResolvedExc],
    },
    rawLockfile: makeLockfile(),
    referenceDateIso: "2026-12-22",
  });
  assert.equal(partialStaleResult.passed, false);
  assert.ok(
    partialStaleResult.violations.some(
      (v) => v.rule === "AUDIT-EXCEPTION-OBSOLETE" && v.target.includes("GHSA-vcc3-ghjq-m6fr"),
    ),
  );
});

test("DEP-007 repository policy & lockfile check accepts valid proposed or approved records while isolated check proves activation behavior", () => {
  const rawPolicy = JSON.parse(
    fs.readFileSync(path.join(projectRoot, "npm-audit-exceptions.json"), "utf8"),
  ) as AuditExceptionPolicy;
  const rawLockfile = JSON.parse(
    fs.readFileSync(path.join(projectRoot, "package-lock.json"), "utf8"),
  ) as NpmLockfile;

  assert.equal(rawPolicy.version, 1);
  assert.equal(rawPolicy.maxExceptionWindowDays, 30);
  assert.ok(rawPolicy.exceptions.length >= 5);

  // Accept either structurally valid proposed records OR structurally & chronologically valid approved records.
  for (const record of rawPolicy.exceptions) {
    assert.ok(record.approval.status === "proposed" || record.approval.status === "approved");
    if (record.approval.status === "approved") {
      assert.equal(record.approval.approved, true);
      assert.equal(typeof record.approval.approvedBy, "string");
      assert.ok((record.approval.approvedBy ?? "").trim().length > 0);
      assert.equal(typeof record.approval.approvedOn, "string");
    } else {
      assert.equal(record.approval.approved, false);
      assert.equal(record.approval.approvedBy, null);
      assert.equal(record.approval.approvedOn, null);
    }
  }

  const repoValidation = validatePolicyAgainstLockfile({
    rawPolicy,
    rawLockfile,
  });
  assert.equal(
    repoValidation.passed,
    true,
    `Repository policy/lockfile validation failed: ${JSON.stringify(repoValidation.violations)}`,
  );

  // Isolated positive proof: if a maintainer approves all repository records with valid chronology,
  // the real 18-package vulnerability graph and real package-lock.json evaluate cleanly with 0 violations.
  const approvedClone: AuditExceptionPolicy = {
    ...rawPolicy,
    exceptions: rawPolicy.exceptions.map((exc) => ({
      ...exc,
      approval: {
        status: "approved",
        approved: true,
        approvedBy: "maintainer@dentrooper360",
        approvedOn: exc.reviewedOn,
        decisionReference: "DEC-DEP-03 approved in isolated test",
      },
    })),
  };
  const repoReport = buildRepositoryCurrentReport();
  const approvedEval = evaluateNpmAuditExecution({
    fullAudit: makeAuditExecution(repoReport, 1),
    prodAudit: makeAuditExecution(repoReport, 1),
    rawPolicy: approvedClone,
    rawLockfile,
    referenceDateIso: "2026-12-22",
  });
  assert.equal(
    approvedEval.passed,
    true,
    `Expected approved clone to pass cleanly, got: ${JSON.stringify(approvedEval.violations)}`,
  );
  assert.equal(approvedEval.summary.matchedApprovedExceptions.length, rawPolicy.exceptions.length);
});
