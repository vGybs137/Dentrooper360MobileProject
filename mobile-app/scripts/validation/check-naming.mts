import path from "node:path";
import { fileURLToPath } from "node:url";
import { runValidator } from "./lib/run-validator.mts";
import { analyzeNaming } from "./naming/analyze-naming.mts";

const projectRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../..");
process.exit(runValidator(projectRoot, "naming", analyzeNaming));
