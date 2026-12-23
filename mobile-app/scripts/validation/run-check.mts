import { spawnSync } from "node:child_process";
import path from "node:path";
import { fileURLToPath } from "node:url";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");

const rawArgs = process.argv.slice(2);
const allowedFlags = new Set(["--include-audit"]);
const unknownFlags = rawArgs.filter((arg) => !allowedFlags.has(arg));
if (unknownFlags.length > 0) {
  console.error(`Unknown run-check option(s): ${unknownFlags.join(", ")}`);
  process.exit(1);
}

const includeAudit = rawArgs.includes("--include-audit");

const gates = [
  { name: "typecheck", command: "npm", args: ["run", "typecheck"] },
  { name: "lint:ci", command: "npm", args: ["run", "lint:ci"] },
  { name: "check:architecture", command: "npm", args: ["run", "check:architecture"] },
  { name: "check:naming", command: "npm", args: ["run", "check:naming"] },
  { name: "check:responsibilities", command: "npm", args: ["run", "check:responsibilities"] },
  { name: "check:baseline-integrity", command: "npm", args: ["run", "check:baseline-integrity"] },
  { name: "test:validation", command: "npm", args: ["run", "test:validation"] },
  { name: "test:hardening", command: "npm", args: ["run", "test:hardening"] },
  { name: "i18n:check", command: "npm", args: ["run", "i18n:check"] },
  ...(includeAudit
    ? [{ name: "audit:ci", command: "npm", args: ["run", "audit:ci"] }]
    : []),
];

let failed = false;
for (const gate of gates) {
  console.log(`\n== ${gate.name} ==`);
  const result = spawnSync(gate.command, gate.args, {
    cwd: projectRoot,
    stdio: "inherit",
    shell: true,
    env: process.env,
  });
  const status = result.status ?? 1;
  console.log(`${gate.name} exit ${status}`);
  if (status !== 0) {
    failed = true;
  }
}

process.exit(failed ? 1 : 0);
