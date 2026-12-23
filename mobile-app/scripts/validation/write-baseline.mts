import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { analyzeArchitecture } from "./architecture/analyze-architecture.mts";
import { baselineFromDiagnostics } from "./lib/baseline.mts";
import { sortDiagnostics } from "./lib/diagnostics.mts";
import { loadPolicy } from "./lib/policy.mts";
import { analyzeNaming } from "./naming/analyze-naming.mts";
import { analyzeResponsibilities } from "./responsibilities/analyze-responsibilities.mts";

if (process.env.GITHUB_ACTIONS === "true") {
  console.error("Refusing to write the architecture baseline in GitHub Actions.");
  process.exit(1);
}

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
const baselinePath = path.join(projectRoot, "architecture-baseline.json");
if (process.argv.includes("--replace-unreviewed")) {
  console.error("Refusing --replace-unreviewed. Baseline expansion requires a reviewed migration update, not a rewrite.");
  process.exit(1);
}
if (fs.existsSync(baselinePath)) {
  console.error("architecture-baseline.json already exists. Refusing to regenerate it.");
  process.exit(1);
}

const loaded = loadPolicy(projectRoot);
const diagnostics = sortDiagnostics([
  ...analyzeArchitecture(loaded),
  ...analyzeNaming(loaded),
  ...analyzeResponsibilities(loaded),
]);
const baseline = baselineFromDiagnostics(diagnostics, "239e4bac79959ff7fdc9e994d94e4faabe65211f");
fs.writeFileSync(baselinePath, `${JSON.stringify(baseline, null, 2)}\n`);
console.log(`Wrote ${baseline.violations.length} baseline violations and ${baseline.metrics.length} metric ceilings.`);
