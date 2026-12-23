import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  evaluateNpmAuditExecution,
  type NpmAuditCommandExecution,
} from "./lib/npm-audit-policy.mts";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
const artifactsDir = path.join(projectRoot, "artifacts");
const rawAuditPath = path.join(artifactsDir, "npm-audit.json");
const rawProdAuditPath = path.join(artifactsDir, "npm-audit-prod.json");
const exceptionsPath = path.join(projectRoot, "npm-audit-exceptions.json");
const lockfilePath = path.join(projectRoot, "package-lock.json");

function runNpmAudit(extraArgs: readonly string[]): NpmAuditCommandExecution {
  const isWin = process.platform === "win32";
  const command = isWin ? (process.env.ComSpec ?? "cmd.exe") : "npm";
  const args = isWin
    ? ["/d", "/s", "/c", "npm", "audit", ...extraArgs, "--json"]
    : ["audit", ...extraArgs, "--json"];

  const res = spawnSync(command, args, {
    cwd: projectRoot,
    env: process.env,
    encoding: "utf8",
    maxBuffer: 50 * 1024 * 1024,
  });

  return {
    status: res.status,
    signal: res.signal,
    stdout: res.stdout ?? "",
    stderr: res.stderr ?? "",
    errorMessage: res.error ? res.error.message : undefined,
  };
}

fs.mkdirSync(artifactsDir, { recursive: true });

const fullAudit = runNpmAudit([]);
fs.writeFileSync(rawAuditPath, fullAudit.stdout, "utf8");

const prodAudit = runNpmAudit(["--omit=dev"]);
fs.writeFileSync(rawProdAuditPath, prodAudit.stdout, "utf8");

let rawPolicy: unknown = null;
let rawLockfile: unknown = null;
try {
  rawPolicy = JSON.parse(fs.readFileSync(exceptionsPath, "utf8"));
} catch (error) {
  console.error(
    `[AUDIT-POLICY-INVALID] Failed to read npm-audit-exceptions.json: ${error instanceof Error ? error.message : String(error)}`,
  );
  process.exit(1);
}

try {
  rawLockfile = JSON.parse(fs.readFileSync(lockfilePath, "utf8"));
} catch (error) {
  console.error(
    `[AUDIT-POLICY-INVALID] Failed to read package-lock.json: ${error instanceof Error ? error.message : String(error)}`,
  );
  process.exit(1);
}

const evaluation = evaluateNpmAuditExecution({
  fullAudit,
  prodAudit,
  rawPolicy,
  rawLockfile,
});

console.log(
  `npm-audit summary: totalPackages=${evaluation.summary.totalVulnerablePackages} directAdvisoryPackages=${evaluation.summary.directAdvisoryPackages} propagatedPackages=${evaluation.summary.propagatedPackages} approvedExceptionsMatched=${evaluation.summary.matchedApprovedExceptions.length} proposedExceptionsPending=${evaluation.summary.matchedProposedExceptions.length}`,
);

if (evaluation.passed) {
  console.log("npm audit check passed (all findings zero or covered by active approved non-expired exceptions).");
  process.exit(0);
}

for (const violation of evaluation.violations) {
  console.error(`[${violation.rule}] ${violation.target}: ${violation.message}`);
}

process.exit(1);
