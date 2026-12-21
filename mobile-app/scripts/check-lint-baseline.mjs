// Compares `expo lint` diagnostics with eslint-baseline.json.
// Every diagnostic is printed. This script does not disable ESLint rules.
// Identity is file, severity, rule, message, source line, fatal, and suppression.
// Line numbers remain in the log so a move within a file is not a new finding.
// Counts must match. Refresh the baseline with --write after a reviewed lint change.

import { spawnSync } from "node:child_process";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const baselinePath = path.join(root, "eslint-baseline.json");
const reportPath = path.join(root, "artifacts", "eslint-report.json");
const write = process.argv.includes("--write");

if (write && process.env.GITHUB_ACTIONS === "true") {
  console.error("Refusing to rewrite the lint baseline in GitHub Actions.");
  process.exit(1);
}

const expoCli = path.join(root, "node_modules", "expo", "bin", "cli");
if (!fs.existsSync(expoCli)) {
  console.error("The local Expo CLI is not installed. Run npm ci in mobile-app.");
  process.exit(1);
}

fs.mkdirSync(path.dirname(reportPath), { recursive: true });
fs.rmSync(reportPath, { force: true });

const lint = spawnSync(
  process.execPath,
  [
    expoCli,
    "lint",
    "--no-cache",
    "--",
    "--format",
    "json",
    "--output-file",
    reportPath,
  ],
  {
    cwd: root,
    env: process.env,
    stdio: "inherit",
  },
);

if (lint.error) {
  console.error(lint.error);
  process.exit(1);
}

// ESLint exits 1 when it reports errors. Exit 2 means the lint command failed.
if (lint.status !== 0 && lint.status !== 1) {
  console.error(`expo lint failed with exit code ${lint.status}.`);
  process.exit(lint.status ?? 1);
}

if (!fs.existsSync(reportPath)) {
  console.error("expo lint did not write a JSON report.");
  process.exit(1);
}

const report = JSON.parse(fs.readFileSync(reportPath, "utf8"));
if (!Array.isArray(report)) {
  console.error("expo lint JSON report was not an array.");
  process.exit(1);
}

function relativeFile(filePath) {
  return path.relative(root, filePath).split(path.sep).join("/");
}

function sourceLine(filePath, line) {
  if (!line) {
    return "";
  }

  let text;
  try {
    text = fs.readFileSync(filePath, "utf8");
  } catch {
    return "";
  }

  return (text.split(/\r?\n/)[line - 1] ?? "").trim().slice(0, 500);
}

function stableMessage(message, filePath) {
  let text = (message ?? "").replaceAll("\r\n", "\n").replaceAll("\\", "/");
  const rootPosix = root.replaceAll("\\", "/");
  const relative = filePath ? relativeFile(filePath) : "";
  if (rootPosix) {
    text = text.replaceAll(new RegExp(rootPosix.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"), "ig"), ".");
  }

  const kept = [];
  for (const line of text.split("\n")) {
    const trimmed = line.trim();
    if (/^\d+\s\|/.test(trimmed) || /^>\s*\d+\s\|/.test(trimmed)) {
      break;
    }
    if (/:\d+:\d+$/.test(trimmed) && relative && trimmed.includes(relative)) {
      continue;
    }
    kept.push(line);
  }

  return kept.join("\n").trim();
}

function occurrenceFrom(filePath, message, suppressed) {
  const severity = message.severity === 2 ? "error" : "warning";
  return {
    file: relativeFile(filePath),
    line: message.line ?? 0,
    column: message.column ?? 0,
    severity,
    ruleId: message.ruleId ?? null,
    message: stableMessage(message.message, filePath),
    source: sourceLine(filePath, message.line),
    fatal: message.fatal === true,
    suppressed,
  };
}

const occurrences = [];
for (const file of report) {
  const filePath = file.filePath;
  for (const message of file.messages ?? []) {
    occurrences.push(occurrenceFrom(filePath, message, false));
  }
  for (const message of file.suppressedMessages ?? []) {
    occurrences.push(occurrenceFrom(filePath, message, true));
  }
}

occurrences.sort((left, right) => {
  return (
    left.file.localeCompare(right.file, "en") ||
    left.line - right.line ||
    left.column - right.column ||
    left.severity.localeCompare(right.severity, "en") ||
    String(left.ruleId).localeCompare(String(right.ruleId), "en") ||
    left.message.localeCompare(right.message, "en") ||
    Number(left.suppressed) - Number(right.suppressed)
  );
});

const errors = occurrences.filter((item) => item.severity === "error" && !item.suppressed).length;
const warnings = occurrences.filter((item) => item.severity === "warning" && !item.suppressed).length;
const suppressed = occurrences.filter((item) => item.suppressed).length;

for (const item of occurrences) {
  const rule = item.ruleId ?? "parse";
  const suffix = item.suppressed ? " [suppressed]" : "";
  const fatal = item.fatal ? " fatal" : "";
  console.log(
    `${item.file}:${item.line}:${item.column} ${item.severity}${fatal} ${rule} ${item.message}${suffix}`,
  );
}
console.log(`eslint: ${errors} errors, ${warnings} warnings, ${suppressed} suppressed`);

if (errors > 0 || warnings > 0) {
  console.error(
    `Active ESLint debt is retired under permanent enforcement (${errors} errors, ${warnings} warnings). Fix all actionable ESLint diagnostics rather than recording them in eslint-baseline.json.`,
  );
  process.exit(1);
}

function identity(entry) {
  return JSON.stringify([
    entry.file,
    entry.severity,
    entry.ruleId,
    entry.message,
    entry.source,
    entry.fatal,
    entry.suppressed,
  ]);
}

function aggregate(items) {
  const counts = new Map();
  for (const item of items) {
    const key = identity(item);
    const current = counts.get(key);
    if (current) {
      current.count += 1;
    } else {
      counts.set(key, {
        file: item.file,
        severity: item.severity,
        ruleId: item.ruleId,
        message: item.message,
        source: item.source,
        fatal: item.fatal,
        suppressed: item.suppressed,
        count: 1,
      });
    }
  }

  return [...counts.values()].sort((left, right) => identity(left).localeCompare(identity(right), "en"));
}

const diagnostics = aggregate(occurrences);
const baseline = {
  version: 1,
  command: "expo lint --no-cache",
  identity:
    "file, severity, ruleId, message, source line, fatal, and suppressed. Line numbers are logged and are not part of the identity.",
  diagnostics,
};

if (write) {
  fs.writeFileSync(baselinePath, `${JSON.stringify(baseline, null, 2)}\n`);
  console.log(`Wrote ${diagnostics.length} lint baseline groups to eslint-baseline.json.`);
  process.exit(0);
}

if (!fs.existsSync(baselinePath)) {
  console.error("eslint-baseline.json is missing. Create it with node scripts/check-lint-baseline.mjs --write.");
  process.exit(1);
}

const expected = JSON.parse(fs.readFileSync(baselinePath, "utf8"));
if (expected.version !== 1 || !Array.isArray(expected.diagnostics)) {
  console.error("eslint-baseline.json is not version 1.");
  process.exit(1);
}

const actualByKey = new Map(diagnostics.map((entry) => [identity(entry), entry]));
const expectedByKey = new Map(expected.diagnostics.map((entry) => [identity(entry), entry]));
const added = [];
const removed = [];
const changed = [];

for (const [key, entry] of actualByKey) {
  const prior = expectedByKey.get(key);
  if (!prior) {
    added.push(entry);
  } else if (prior.count !== entry.count) {
    changed.push({ entry, expected: prior.count, actual: entry.count });
  }
}

for (const [key, entry] of expectedByKey) {
  if (!actualByKey.has(key)) {
    removed.push(entry);
  }
}

if (added.length === 0 && removed.length === 0 && changed.length === 0) {
  console.log(`Lint baseline matches ${diagnostics.length} tracked groups.`);
  process.exit(0);
}

function describe(entry) {
  const rule = entry.ruleId ?? "parse";
  const suffix = entry.suppressed ? " [suppressed]" : "";
  return `${entry.file} ${entry.severity} ${rule} x${entry.count} ${entry.message}${suffix}`;
}

console.error("Lint diagnostics do not match eslint-baseline.json.");
for (const entry of added) {
  console.error(`added ${describe(entry)}`);
}
for (const entry of removed) {
  console.error(`removed ${describe(entry)}`);
}
for (const item of changed) {
  console.error(
    `count ${item.expected} -> ${item.actual} ${describe({ ...item.entry, count: item.actual })}`,
  );
}
console.error(
  "Update eslint-baseline.json with node scripts/check-lint-baseline.mjs --write only when the lint change is reviewed. Do not disable a rule to force a match.",
);
process.exit(1);
