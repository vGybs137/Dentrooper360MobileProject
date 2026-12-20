import path from "node:path";
import { fileURLToPath } from "node:url";
import { analyzeArchitecture } from "./architecture/analyze-architecture.mts";
import { runValidator } from "./lib/run-validator.mts";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
process.exit(runValidator(projectRoot, "architecture", analyzeArchitecture));
