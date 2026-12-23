import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import type { ArchitectureBaseline } from "./lib/baseline.mts";
import {
  compareBaselineIntegrity,
  compareEslintBaselineIntegrity,
  type EslintBaseline,
} from "./lib/baseline-integrity.mts";
import { loadJson } from "./lib/load-json.mts";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
const repoRoot = path.resolve(projectRoot, "..");

function git(args: string[]): { status: number; stdout: string; stderr: string } {
  const result = spawnSync("git", args, {
    cwd: repoRoot,
    encoding: "utf8",
  });
  return {
    status: result.status ?? 1,
    stdout: result.stdout ?? "",
    stderr: result.stderr ?? "",
  };
}

function resolveCompareRef(): string {
  if (process.env.BASELINE_COMPARE_REF && process.env.BASELINE_COMPARE_REF.trim()) {
    return process.env.BASELINE_COMPARE_REF.trim();
  }
  if (process.env.GITHUB_BASE_REF) {
    return `origin/${process.env.GITHUB_BASE_REF}`;
  }
  if (process.env.GITHUB_EVENT_BEFORE && !/^0+$/.test(process.env.GITHUB_EVENT_BEFORE)) {
    return process.env.GITHUB_EVENT_BEFORE;
  }
  return "HEAD";
}

function readGitJson<T>(ref: string, repoRelativePath: string): T {
  const shown = git(["show", `${ref}:${repoRelativePath}`]);
  if (shown.status !== 0) {
    throw new Error(
      `Unable to read ${repoRelativePath} from approved revision ${ref}. ${shown.stderr.trim()}`,
    );
  }
  return JSON.parse(shown.stdout) as T;
}

const compareRef = resolveCompareRef();
const verify = git(["rev-parse", "--verify", compareRef]);
if (verify.status !== 0) {
  console.error(`Approved baseline comparison revision ${compareRef} is not available.`);
  process.exit(1);
}

const previousArchitecture = readGitJson<ArchitectureBaseline>(
  compareRef,
  "mobile-app/architecture-baseline.json",
);
const currentArchitecture = loadJson<ArchitectureBaseline>(
  path.join(projectRoot, "architecture-baseline.json"),
);
const previousEslint = readGitJson<EslintBaseline>(compareRef, "mobile-app/eslint-baseline.json");
const currentEslint = loadJson<EslintBaseline>(path.join(projectRoot, "eslint-baseline.json"));

if (!fs.existsSync(path.join(projectRoot, "architecture-baseline.json"))) {
  console.error("architecture-baseline.json is missing.");
  process.exit(1);
}

const architecture = compareBaselineIntegrity(previousArchitecture, currentArchitecture);
const eslint = compareEslintBaselineIntegrity(
  previousEslint,
  currentEslint,
  currentArchitecture.pathMappings ?? [],
  { forbidUnsuppressed: true },
);

console.log(`baseline-integrity: compared against ${compareRef}`);
console.log(`baseline-integrity: ${architecture.relocated} relocated architecture entries`);
console.log(`baseline-integrity: ${architecture.resolvedRemoved} architecture violations moved out of the active baseline`);
console.log(`baseline-integrity: ${architecture.ceilingReductions} metric ceiling reductions`);
console.log(`baseline-integrity: ${eslint.relocated} relocated ESLint entries`);
console.log(`baseline-integrity: ${eslint.findings.length + architecture.findings.length} integrity findings`);

for (const finding of [...architecture.findings, ...eslint.findings]) {
  console.error(`ERROR BASELINE-INTEGRITY ${finding.kind}: ${finding.detail}`);
}

if (architecture.findings.length > 0 || eslint.findings.length > 0) {
  process.exit(1);
}
