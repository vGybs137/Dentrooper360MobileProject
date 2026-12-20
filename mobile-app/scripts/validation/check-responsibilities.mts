import path from "node:path";
import { fileURLToPath } from "node:url";
import { runValidator } from "./lib/run-validator.mts";
import { analyzeResponsibilities } from "./responsibilities/analyze-responsibilities.mts";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
process.exit(runValidator(projectRoot, "responsibilities", analyzeResponsibilities));
