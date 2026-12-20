import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import test from "node:test";
import { fileURLToPath } from "node:url";
import { analyzeArchitecture } from "../architecture/analyze-architecture.mts";
import { compareWithBaseline, type ArchitectureBaseline } from "../lib/baseline.mts";
import { fingerprint } from "../lib/diagnostics.mts";
import { loadPolicy } from "../lib/policy.mts";
import { analyzeNaming } from "../naming/analyze-naming.mts";
import { analyzeResponsibilities } from "../responsibilities/analyze-responsibilities.mts";

const fixturePolicy = {
  version: 1,
  sourceRoot: "src",
  targetRoots: ["app", "bootstrap", "features", "core", "shared", "design-system", "localization"],
  legacyRoots: [],
  features: ["patients", "appointments"],
  coreModules: ["api", "database"],
  layerAllowlist: {
    app: ["bootstrap", "features", "shared", "design-system", "localization"],
    bootstrap: ["features", "core", "shared", "design-system", "localization"],
    features: ["core", "shared", "design-system", "localization"],
    core: ["shared"],
    "design-system": ["shared"],
    localization: ["shared"],
    shared: [],
  },
  featureAllowlist: {
    patients: [],
    appointments: ["patients"],
  },
  coreAllowlist: {
    api: [],
    database: [],
  },
  publicEntryPoints: {
    "features/patients": ["src/features/patients/index.ts"],
    "features/appointments": ["src/features/appointments/index.ts"],
    "core/api": ["src/core/api/index.ts"],
    "core/database": ["src/core/database/index.ts"],
    shared: ["src/shared/index.ts"],
  },
  legacyGlobalBarrels: [],
  routeRoots: ["src/app"],
  prohibitedRouteImportPatterns: ["@/core/database", "@/database"],
  frameworkExceptions: [
    {
      path: "src/app/**",
      rule: "NAME-DEFAULT-EXPORT",
      justification: "Expo Router default exports.",
      approver: "test",
      expiresOn: null,
      removalCondition: "framework",
    },
    {
      path: "src/app/**",
      rule: "RESP-DEFAULT-EXPORT",
      justification: "Expo Router default exports.",
      approver: "test",
      expiresOn: null,
      removalCondition: "framework",
    },
  ],
  exceptions: [],
  approvedNameExceptions: [],
  naming: {
    bannedGenericFilenames: ["utils", "helpers", "types", "constants"],
    bannedGenericTokens: ["Helper", "Manager"],
  },
  responsibilities: {
    nclocWarning: 250,
    nclocHardLimit: 400,
    functionNclocReview: 60,
    complexityReview: 15,
  },
};

function writeFile(root: string, relative: string, contents: string): void {
  const absolute = path.join(root, relative);
  fs.mkdirSync(path.dirname(absolute), { recursive: true });
  fs.writeFileSync(absolute, contents);
}

function createWorkspace(files: Record<string, string>, extras?: { policy?: unknown; baseline?: ArchitectureBaseline; ownerMap?: Record<string, string> }): string {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), "dentrooper-validation-"));
  writeFile(
    root,
    "tsconfig.json",
    JSON.stringify({
      compilerOptions: {
        strict: true,
        module: "ESNext",
        moduleResolution: "bundler",
        jsx: "react-jsx",
        baseUrl: ".",
        paths: { "@/*": ["./src/*"] },
      },
      include: ["src/**/*"],
    }),
  );
  writeFile(root, "architecture-policy.json", JSON.stringify(extras?.policy ?? fixturePolicy, null, 2));
  writeFile(
    root,
    "architecture-owner-map.json",
    JSON.stringify({ version: 1, sourceCommit: "fixture", owners: extras?.ownerMap ?? {} }, null, 2),
  );
  writeFile(
    root,
    "architecture-baseline.json",
    JSON.stringify(
      extras?.baseline ?? {
        version: 1,
        sourceCommit: "fixture",
        generatedFrom: "fixture",
        pathMappings: [],
        violations: [],
        metrics: [],
        resolved: [],
      },
      null,
      2,
    ),
  );
  for (const [relative, contents] of Object.entries(files)) {
    writeFile(root, relative, contents);
  }
  return root;
}

function rulesOf(diagnostics: { rule: string }[]): string[] {
  return [...new Set(diagnostics.map((item) => item.rule))].sort();
}

test("valid feature public API import is accepted", () => {
  const root = createWorkspace({
    "src/features/patients/index.ts": 'export { PatientCard } from "./PatientCard";\n',
    "src/features/patients/PatientCard.ts": "export function PatientCard() { return null; }\n",
    "src/features/appointments/index.ts": 'export { AppointmentRow } from "./AppointmentRow";\n',
    "src/features/appointments/AppointmentRow.ts":
      'import { PatientCard } from "@/features/patients";\nexport function AppointmentRow() { return PatientCard(); }\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.equal(diagnostics.filter((item) => item.rule.startsWith("ARCH-")).length, 0);
});

test("prohibited deep import is rejected", () => {
  const root = createWorkspace({
    "src/features/patients/index.ts": 'export { PatientCard } from "./PatientCard";\n',
    "src/features/patients/PatientCard.ts": "export function PatientCard() { return null; }\n",
    "src/features/appointments/AppointmentRow.ts":
      'import { PatientCard } from "@/features/patients/PatientCard";\nexport function AppointmentRow() { return PatientCard(); }\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "ARCH-DEEP-FEATURE"));
});

test("relative import boundary bypass is rejected", () => {
  const root = createWorkspace({
    "src/features/patients/PatientCard.ts": "export function PatientCard() { return null; }\n",
    "src/features/appointments/AppointmentRow.ts":
      'import { PatientCard } from "../patients/PatientCard";\nexport function AppointmentRow() { return PatientCard(); }\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "ARCH-RELATIVE-ESCAPE"));
});

test("TypeScript alias boundary bypass is rejected", () => {
  const root = createWorkspace({
    "src/features/patients/secret.ts": "export const secret = 1;\n",
    "src/features/appointments/AppointmentRow.ts":
      'import { secret } from "@/features/patients/secret";\nexport const value = secret;\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "ARCH-DEEP-FEATURE" || item.rule === "ARCH-PUBLIC-ENTRY"));
});

test("re-export boundary bypass is rejected", () => {
  const root = createWorkspace({
    "src/features/patients/secret.ts": "export const secret = 1;\n",
    "src/features/appointments/index.ts": 'export { secret } from "@/features/patients/secret";\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "ARCH-DEEP-FEATURE" || item.rule === "ARCH-PUBLIC-ENTRY"));
});

test("circular dependencies are rejected", () => {
  const root = createWorkspace({
    "src/shared/a.ts": 'import { b } from "./b";\nexport const a = b;\n',
    "src/shared/b.ts": 'import { a } from "./a";\nexport const b = a;\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "ARCH-CYCLE"));
});

test("approved core graph rejects edges outside the allowlist", () => {
  const policy = { ...fixturePolicy, coreAllowlist: { api: [], database: ["api"] } };
  const root = createWorkspace(
    {
      "src/core/api/index.ts": 'export { client } from "./client";\n',
      "src/core/api/client.ts": 'import { db } from "@/core/database";\nexport const client = db;\n',
      "src/core/database/index.ts": 'export { db } from "./db";\n',
      "src/core/database/db.ts": "export const db = 1;\n",
    },
    { policy },
  );
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(
    diagnostics.some((item) => item.rule === "ARCH-CORE-DEPENDENCY" && item.file === "src/core/api/client.ts"),
  );
});

test("approved core graph accepts allowlisted public imports", () => {
  const policy = { ...fixturePolicy, coreAllowlist: { api: [], database: ["api"] } };
  const root = createWorkspace(
    {
      "src/core/api/index.ts": 'export { client } from "./client";\n',
      "src/core/api/client.ts": "export const client = 1;\n",
      "src/core/database/index.ts": 'export { db } from "./db";\n',
      "src/core/database/db.ts": 'import { client } from "@/core/api";\nexport const db = client;\n',
    },
    { policy },
  );
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.equal(diagnostics.some((item) => item.rule === "ARCH-CORE-DEPENDENCY"), false);
});

test("type-only dependencies are included in the graph", () => {
  const root = createWorkspace({
    "src/features/patients/types.ts": "export type PatientId = string;\n",
    "src/features/appointments/AppointmentRow.ts":
      'import type { PatientId } from "@/features/patients/types";\nexport type RowId = PatientId;\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.target === "src/features/patients/types.ts"));
});

test("literal dynamic imports are resolved", () => {
  const root = createWorkspace({
    "src/features/patients/secret.ts": "export const secret = 1;\n",
    "src/features/appointments/load.ts":
      'export async function load() { return import("@/features/patients/secret"); }\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.target === "src/features/patients/secret.ts"));
});

test("platform-specific module resolution includes platform variants", () => {
  const root = createWorkspace({
    "src/shared/Widget.tsx": "export function Widget() { return null; }\n",
    "src/shared/Widget.web.tsx": "export function Widget() { return null; }\n",
    "src/features/appointments/Screen.ts":
      'import { Widget } from "@/shared/Widget";\nexport function Screen() { return Widget(); }\n',
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.target === "src/shared/Widget.web.tsx" || item.target === "src/shared/Widget.tsx"));
});

test("invalid filenames are rejected", () => {
  const root = createWorkspace({
    "src/shared/utils.ts": "export const value = 1;\n",
  });
  const diagnostics = analyzeNaming(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "NAME-GENERIC-FILE"));
});

test("invalid directory names are rejected", () => {
  const root = createWorkspace({
    "src/shared/BadFolder/value.ts": "export const value = 1;\n",
  });
  const diagnostics = analyzeNaming(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "NAME-DIRECTORY"));
});

test("multiple independent runtime exports are rejected", () => {
  const root = createWorkspace({
    "src/shared/pair.ts": "export function one() { return 1; }\nexport function two() { return 2; }\n",
  });
  const diagnostics = analyzeResponsibilities(loadPolicy(root));
  assert.ok(diagnostics.some((item) => item.rule === "RESP-MULTI-EXPORT"));
});

test("store files may export their selector hooks and actions", () => {
  const root = createWorkspace({
    "src/shared/state/counterStore.ts":
      "export const useCounterStore = () => 1;\nexport const useCounterValue = () => 1;\nexport const useCounterIsReady = () => true;\nexport function resetCounter() {}\n",
  });
  const naming = analyzeNaming(loadPolicy(root));
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.equal(naming.some((item) => item.rule === "NAME-HOOK-FILE"), false);
  assert.deepEqual(rulesOf(responsibilities), []);
});

test("store exemption requires the useDomainStore export matching the filename", () => {
  const root = createWorkspace({
    "src/shared/state/counterStore.ts": "export const useOtherStore = () => 1;\nexport const useCounterValue = () => 1;\nexport const useCounterIsReady = () => true;\n",
  });
  const naming = analyzeNaming(loadPolicy(root));
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.ok(naming.some((item) => item.rule === "NAME-HOOK-FILE"));
  assert.ok(responsibilities.some((item) => item.rule === "RESP-MULTI-HOOK"));
});

test("UPPER_SNAKE constants are not counted as components", () => {
  const root = createWorkspace({
    "src/shared/EmptyPanel.tsx": "export const EMPTY_PANEL_SIZE = 4;\nexport function EmptyPanel() { return null; }\n",
  });
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.equal(responsibilities.some((item) => item.rule === "RESP-MULTI-COMPONENT"), false);
  assert.ok(responsibilities.some((item) => item.rule === "RESP-MULTI-EXPORT"));
});

test("context files may export the context and its accessor hook", () => {
  const root = createWorkspace({
    "src/shared/state/ThemeModeContext.tsx":
      "export const ThemeModeContext = { value: 1 };\nexport function useThemeMode() { return 1; }\n",
  });
  const naming = analyzeNaming(loadPolicy(root));
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.equal(naming.some((item) => item.rule === "NAME-HOOK-FILE"), false);
  assert.deepEqual(rulesOf(responsibilities), []);
});

test("context exemption does not cover additional exports", () => {
  const root = createWorkspace({
    "src/shared/state/ThemeModeProvider.tsx":
      "export function ThemeModeProvider() { return null; }\nexport function useThemeMode() { return 1; }\nexport function isDarkMode() { return true; }\n",
  });
  const naming = analyzeNaming(loadPolicy(root));
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.ok(naming.some((item) => item.rule === "NAME-HOOK-FILE"));
  assert.ok(responsibilities.some((item) => item.rule === "RESP-MULTI-EXPORT"));
});

test("name.constants.ts collections of UPPER_SNAKE constants are accepted", () => {
  const root = createWorkspace({
    "src/shared/brandLogo.constants.ts": "export const BRAND_MARK_SIZE = 1;\nexport const BRAND_WORDMARK_WIDTH = 2;\n",
  });
  assert.deepEqual(rulesOf(analyzeNaming(loadPolicy(root))), []);
  assert.deepEqual(rulesOf(analyzeResponsibilities(loadPolicy(root))), []);
});

test("name.constants.ts files may not export functions", () => {
  const root = createWorkspace({
    "src/shared/brandLogo.constants.ts": "export const BRAND_MARK_SIZE = 1;\nexport function brandWidth() { return 2; }\n",
  });
  assert.ok(analyzeResponsibilities(loadPolicy(root)).some((item) => item.rule === "RESP-MULTI-EXPORT"));
});

test("name.types.ts contract files are accepted and generic stems are still rejected", () => {
  const accepted = createWorkspace({
    "src/shared/timedEventLayout.types.ts": "export type TimedEvent = { id: string };\n",
  });
  assert.deepEqual(rulesOf(analyzeNaming(loadPolicy(accepted))), []);
  const rejected = createWorkspace({
    "src/shared/utils.types.ts": "export type Value = number;\n",
    "src/shared/Bad-Name.constants.ts": "export const VALUE = 1;\n",
  });
  const naming = analyzeNaming(loadPolicy(rejected));
  assert.ok(naming.some((item) => item.rule === "NAME-GENERIC-FILE"));
  assert.ok(naming.some((item) => item.rule === "NAME-FILE-CASING"));
});

test("impure barrel files are rejected", () => {
  const root = createWorkspace({
    "src/features/patients/index.ts": "export function PatientCard() { return null; }\n",
  });
  const architecture = analyzeArchitecture(loadPolicy(root));
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.ok(architecture.some((item) => item.rule === "ARCH-BARREL-IMPLEMENTATION"));
  assert.ok(responsibilities.some((item) => item.rule === "RESP-BARREL-IMPLEMENTATION"));
});

test("Expo Router index routes are not treated as barrels", () => {
  const root = createWorkspace({
    "src/app/index.tsx": "export default function Index() { return null; }\n",
  });
  const diagnostics = analyzeArchitecture(loadPolicy(root));
  assert.equal(diagnostics.some((item) => item.rule === "ARCH-BARREL-IMPLEMENTATION"), false);
});

test("approved framework exceptions allow Expo Router default exports", () => {
  const root = createWorkspace({
    "src/app/index.tsx": "export default function Index() { return null; }\n",
  });
  const naming = analyzeNaming(loadPolicy(root));
  const responsibilities = analyzeResponsibilities(loadPolicy(root));
  assert.equal(naming.some((item) => item.rule === "NAME-DEFAULT-EXPORT"), false);
  assert.equal(responsibilities.some((item) => item.rule === "RESP-DEFAULT-EXPORT"), false);
});

test("expired exceptions are rejected", () => {
  const policy = {
    ...fixturePolicy,
    exceptions: [
      {
        path: "src/shared/legacy.ts",
        rule: "ARCH-LAYER",
        justification: "temporary",
        approver: "test",
        expiresOn: "2020-01-01",
        removalCondition: "expired",
      },
    ],
  };
  const root = createWorkspace({ "src/shared/legacy.ts": "export const value = 1;\n" }, { policy });
  assert.throws(() => loadPolicy(root, "2026-12-20"), /expired/);
});

test("existing baseline violations are accepted", () => {
  const diagnostic = {
    rule: "NAME-GENERIC-FILE",
    severity: "error" as const,
    file: "src/shared/utils.ts",
    line: null,
    target: "utils",
    symbol: "utils",
    reason: "generic",
  };
  const baseline: ArchitectureBaseline = {
    version: 1,
    sourceCommit: "fixture",
    generatedFrom: "fixture",
    pathMappings: [],
    violations: [
      {
        fingerprint: fingerprint(diagnostic),
        rule: diagnostic.rule,
        file: diagnostic.file,
        target: diagnostic.target,
        symbol: diagnostic.symbol,
      },
    ],
    metrics: [],
    resolved: [],
  };
  const comparison = compareWithBaseline([diagnostic], baseline);
  assert.equal(comparison.introduced.length, 0);
  assert.equal(comparison.accepted.length, 1);
});

test("newly introduced violations are rejected", () => {
  const diagnostic = {
    rule: "NAME-GENERIC-FILE",
    severity: "error" as const,
    file: "src/shared/utils.ts",
    line: null,
    target: "utils",
    symbol: "utils",
    reason: "generic",
  };
  const comparison = compareWithBaseline([diagnostic], {
    version: 1,
    sourceCommit: "fixture",
    generatedFrom: "fixture",
    pathMappings: [],
    violations: [],
    metrics: [],
    resolved: [],
  });
  assert.equal(comparison.introduced.length, 1);
});

test("reintroduced resolved violations are rejected", () => {
  const diagnostic = {
    rule: "NAME-GENERIC-FILE",
    severity: "error" as const,
    file: "src/shared/utils.ts",
    line: null,
    target: "utils",
    symbol: "utils",
    reason: "generic",
  };
  const comparison = compareWithBaseline([diagnostic], {
    version: 1,
    sourceCommit: "fixture",
    generatedFrom: "fixture",
    pathMappings: [],
    violations: [],
    metrics: [],
    resolved: [
      {
        fingerprint: fingerprint(diagnostic),
        rule: diagnostic.rule,
        file: diagnostic.file,
        target: diagnostic.target,
        symbol: diagnostic.symbol,
      },
    ],
  });
  assert.equal(comparison.introduced.length, 1);
  assert.match(comparison.introduced[0].reason, /reintroduced/);
});

test("fixture workspace stays outside application source", () => {
  const here = path.dirname(fileURLToPath(import.meta.url));
  assert.equal(here.includes(`${path.sep}src${path.sep}`), false);
  void rulesOf;
});
