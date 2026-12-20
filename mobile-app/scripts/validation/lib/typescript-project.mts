import fs from "node:fs";
import path from "node:path";
import ts from "typescript";
import { isDeclarationFile, isSourceFile, normalizeRelative, toPosix } from "./paths.mts";

export type ProjectFiles = {
  projectRoot: string;
  sourceFiles: string[];
  program: ts.Program;
  checker: ts.TypeChecker;
  compilerOptions: ts.CompilerOptions;
};

function collectFiles(directory: string, files: string[]): void {
  if (!fs.existsSync(directory)) {
    return;
  }
  for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
    const absolute = path.join(directory, entry.name);
    if (entry.isDirectory()) {
      if (entry.name === "node_modules" || entry.name === "artifacts") {
        continue;
      }
      collectFiles(absolute, files);
      continue;
    }
    if (isSourceFile(entry.name) && !isDeclarationFile(entry.name)) {
      files.push(absolute);
    }
  }
}

export function loadCompilerOptions(projectRoot: string): ts.CompilerOptions {
  const configPath = path.join(projectRoot, "tsconfig.json");
  const read = ts.readConfigFile(configPath, ts.sys.readFile);
  if (read.error) {
    throw new Error(ts.flattenDiagnosticMessageText(read.error.messageText, "\n"));
  }
  const parsed = ts.parseJsonConfigFileContent(read.config, ts.sys, projectRoot);
  return parsed.options;
}

export function loadProject(projectRoot: string, sourceRoot = "src"): ProjectFiles {
  const absoluteFiles: string[] = [];
  collectFiles(path.join(projectRoot, sourceRoot), absoluteFiles);
  absoluteFiles.sort();
  const compilerOptions = loadCompilerOptions(projectRoot);
  const program = ts.createProgram({
    rootNames: absoluteFiles,
    options: {
      ...compilerOptions,
      noEmit: true,
      skipLibCheck: true,
    },
  });
  return {
    projectRoot,
    sourceFiles: absoluteFiles.map((file) => normalizeRelative(projectRoot, file)).sort(),
    program,
    checker: program.getTypeChecker(),
    compilerOptions,
  };
}

export function getSourceFile(project: ProjectFiles, relativePath: string): ts.SourceFile | undefined {
  return project.program.getSourceFile(path.join(project.projectRoot, relativePath));
}

export function lineOf(sourceFile: ts.SourceFile, node: ts.Node): number {
  return sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile)).line + 1;
}

const PLATFORM_SUFFIXES = ["", ".ios", ".android", ".native", ".web"];
const EXTENSIONS = [".ts", ".tsx", ".js", ".jsx", ".mts", ".cts"];

export function expandPlatformVariants(projectRoot: string, resolvedRelative: string): string[] {
  const posix = toPosix(resolvedRelative);
  const parsed = path.posix.parse(posix);
  const platformMatch = parsed.name.match(/^(.*)\.(ios|android|native|web)$/);
  const stem = platformMatch ? platformMatch[1] : parsed.name;
  const directory = parsed.dir;
  const found = new Set<string>();

  for (const platform of PLATFORM_SUFFIXES) {
    for (const extension of EXTENSIONS) {
      const candidate = toPosix(path.posix.join(directory, `${stem}${platform}${extension}`));
      if (fs.existsSync(path.join(projectRoot, candidate))) {
        found.add(candidate);
      }
    }
  }

  if (found.size === 0 && fs.existsSync(path.join(projectRoot, posix))) {
    found.add(posix);
  }
  return [...found].sort();
}

export function resolveModule(
  project: ProjectFiles,
  specifier: string,
  containingFile: string,
): string | null {
  const containingAbsolute = path.join(project.projectRoot, containingFile);
  const resolved = ts.resolveModuleName(
    specifier,
    containingAbsolute,
    project.compilerOptions,
    ts.sys,
  ).resolvedModule;

  if (!resolved) {
    return null;
  }
  if (resolved.isExternalLibraryImport) {
    return null;
  }
  const relative = normalizeRelative(project.projectRoot, resolved.resolvedFileName);
  if (relative.startsWith("..")) {
    return relative;
  }
  return relative;
}
