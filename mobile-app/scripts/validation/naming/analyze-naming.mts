import fs from "node:fs";
import path from "node:path";
import ts from "typescript";
import type { Diagnostic } from "../lib/diagnostics.mts";
import { fileStem, isTestFile, toPosix } from "../lib/paths.mts";
import { findException, type LoadedPolicy } from "../lib/policy.mts";
import { getSourceFile, loadProject, lineOf } from "../lib/typescript-project.mts";

const KEBAB = /^[a-z0-9]+(?:-[a-z0-9]+)*$/;
const PASCAL = /^[A-Z][A-Za-z0-9]*$/;
const CAMEL = /^[a-z][A-Za-z0-9]*$/;
const HOOK = /^use[A-Z][A-Za-z0-9]*$/;
const CONTRACT_SUFFIX = /^([A-Za-z][A-Za-z0-9]*)\.(?:constants|types)$/;
const FRAMEWORK_DIRS = new Set(["app"]);

function isFrameworkDirectory(name: string): boolean {
  return (
    FRAMEWORK_DIRS.has(name) ||
    (name.startsWith("(") && name.endsWith(")")) ||
    (name.startsWith("[") && name.endsWith("]")) ||
    name.startsWith("_")
  );
}

function collectDirectories(projectRoot: string, sourceRoot: string): string[] {
  const directories: string[] = [];
  const walk = (absolute: string): void => {
    for (const entry of fs.readdirSync(absolute, { withFileTypes: true })) {
      if (!entry.isDirectory()) {
        continue;
      }
      const child = path.join(absolute, entry.name);
      directories.push(toPosix(path.relative(projectRoot, child)));
      walk(child);
    }
  };
  walk(path.join(projectRoot, sourceRoot));
  return directories.sort();
}

function exportedRuntimeNames(sourceFile: ts.SourceFile): string[] {
  const names: string[] = [];
  for (const statement of sourceFile.statements) {
    const modifiers = ts.canHaveModifiers(statement) ? ts.getModifiers(statement) : undefined;
    const exported = modifiers?.some((modifier) => modifier.kind === ts.SyntaxKind.ExportKeyword);
    if (!exported) {
      continue;
    }
    if (ts.isFunctionDeclaration(statement) && statement.body && statement.name) {
      names.push(statement.name.text);
    } else if (ts.isClassDeclaration(statement) && statement.name) {
      names.push(statement.name.text);
    } else if (ts.isVariableStatement(statement)) {
      for (const declaration of statement.declarationList.declarations) {
        if (ts.isIdentifier(declaration.name)) {
          names.push(declaration.name.text);
        }
      }
    }
  }
  return names;
}

function exportedClassNames(sourceFile: ts.SourceFile): string[] {
  const names: string[] = [];
  const reexportedLocals = new Set<string>();
  for (const statement of sourceFile.statements) {
    if (ts.isClassDeclaration(statement) && statement.name) {
      const exported = ts.getModifiers(statement)?.some((modifier) => modifier.kind === ts.SyntaxKind.ExportKeyword);
      if (exported) {
        names.push(statement.name.text);
      }
    }
    if (
      ts.isExportDeclaration(statement) &&
      statement.exportClause &&
      ts.isNamedExports(statement.exportClause) &&
      !statement.moduleSpecifier
    ) {
      for (const element of statement.exportClause.elements) {
        reexportedLocals.add(element.name.text);
      }
    }
  }
  for (const statement of sourceFile.statements) {
    if (
      ts.isClassDeclaration(statement) &&
      statement.name &&
      reexportedLocals.has(statement.name.text) &&
      !names.includes(statement.name.text)
    ) {
      names.push(statement.name.text);
    }
  }
  return names;
}

// naming-conventions.md: store files are domainStore.ts exporting useDomainStore; a context or provider
// file exports the component named after the file plus its single accessor hook.
function isStoreOrContextModule(stem: string, runtimeNames: string[]): boolean {
  if (stem.endsWith("Store")) {
    return runtimeNames.includes(`use${stem[0].toUpperCase()}${stem.slice(1)}`);
  }
  if (/(?:Context|Provider)$/.test(stem) && runtimeNames.length === 2 && runtimeNames.includes(stem)) {
    return runtimeNames.filter((name) => HOOK.test(name)).length === 1;
  }
  return false;
}

function hasDefaultExport(sourceFile: ts.SourceFile): boolean {
  return sourceFile.statements.some(
    (statement) =>
      ts.isExportAssignment(statement) ||
      (ts.canHaveModifiers(statement) &&
        ts.getModifiers(statement)?.some((modifier) => modifier.kind === ts.SyntaxKind.DefaultKeyword)),
  );
}

export function analyzeNaming(loaded: LoadedPolicy): Diagnostic[] {
  const { projectRoot, policy } = loaded;
  const project = loadProject(projectRoot, policy.sourceRoot);
  const diagnostics: Diagnostic[] = [];

  for (const directory of collectDirectories(projectRoot, policy.sourceRoot)) {
    const name = path.posix.basename(directory);
    if (isFrameworkDirectory(name) || KEBAB.test(name)) {
      continue;
    }
    diagnostics.push({
      rule: "NAME-DIRECTORY",
      severity: "error",
      file: directory,
      line: null,
      target: name,
      symbol: name,
      reason: "Directory names must be lowercase kebab-case, except framework route groups and generated paths.",
    });
  }

  for (const file of project.sourceFiles) {
    const sourceFile = getSourceFile(project, file);
    if (!sourceFile) {
      continue;
    }
    const stem = fileStem(file);
    const base = path.posix.basename(file);
    // file-responsibilities.md: reusable contracts use name.types.ts and policy constants use name.constants.ts.
    const contractStem = CONTRACT_SUFFIX.exec(stem)?.[1] ?? null;
    const casingStem = contractStem ?? stem;

    if (
      (policy.naming.bannedGenericFilenames.includes(stem.toLowerCase()) ||
        policy.naming.bannedGenericFilenames.includes(casingStem.toLowerCase())) &&
      !isTestFile(file)
    ) {
      diagnostics.push({
        rule: "NAME-GENERIC-FILE",
        severity: "error",
        file,
        line: null,
        target: stem,
        symbol: stem,
        reason: `Filename ${stem} is a prohibited generic dumping-ground name.`,
      });
    }

    for (const token of policy.naming.bannedGenericTokens) {
      if (stem.includes(token) && !findException(policy.approvedNameExceptions, file, "NAME-GENERIC-TOKEN", stem)) {
        diagnostics.push({
          rule: "NAME-GENERIC-TOKEN",
          severity: "error",
          file,
          line: null,
          target: token,
          symbol: stem,
          reason: `Name ${stem} contains the prohibited generic token ${token}.`,
        });
      }
    }

    const isRoute = file.startsWith("src/app/");
    const isComponentFile = /(?:Screen|Sheet|Dialog|List|Row|Card|Button|View|Overlay|Provider)$/.test(stem) || PASCAL.test(stem);
    if (!isRoute && !isTestFile(file) && isComponentFile && !PASCAL.test(stem) && !HOOK.test(stem) && !CAMEL.test(stem)) {
      diagnostics.push({
        rule: "NAME-FILE-CASING",
        severity: "error",
        file,
        line: null,
        target: stem,
        symbol: stem,
        reason: "Implementation filenames must be PascalCase for components/classes or camelCase for hooks and functions.",
      });
    } else if (!isRoute && !isTestFile(file) && !PASCAL.test(casingStem) && !CAMEL.test(casingStem) && stem !== "index") {
      diagnostics.push({
        rule: "NAME-FILE-CASING",
        severity: "error",
        file,
        line: null,
        target: stem,
        symbol: stem,
        reason: "Implementation filenames must be PascalCase or camelCase.",
      });
    }

    if (HOOK.test(stem) === false && exportedRuntimeNames(sourceFile).some((name) => HOOK.test(name)) && !isTestFile(file) && stem !== "index") {
      const hookName = exportedRuntimeNames(sourceFile).find((name) => HOOK.test(name));
      if (hookName && stem !== hookName && !isStoreOrContextModule(stem, exportedRuntimeNames(sourceFile))) {
        diagnostics.push({
          rule: "NAME-HOOK-FILE",
          severity: "error",
          file,
          line: null,
          target: hookName,
          symbol: hookName,
          reason: "Custom hook files must use the useX name and match the primary hook export.",
        });
      }
    }

    if (stem.endsWith("Store") && !/^[a-z][A-Za-z0-9]*Store$/.test(stem)) {
      diagnostics.push({
        rule: "NAME-STORE-FILE",
        severity: "error",
        file,
        line: null,
        target: stem,
        symbol: stem,
        reason: "Store filenames must use domainStore.ts.",
      });
    }

    const runtimeExports = exportedRuntimeNames(sourceFile);
    if (
      PASCAL.test(stem) &&
      runtimeExports.length > 0 &&
      !runtimeExports.includes(stem) &&
      !isRoute &&
      !findException(policy.approvedNameExceptions, file, "NAME-EXPORT-AGREEMENT", stem)
    ) {
      diagnostics.push({
        rule: "NAME-EXPORT-AGREEMENT",
        severity: "error",
        file,
        line: null,
        target: runtimeExports[0] ?? null,
        symbol: stem,
        reason: `PascalCase filename ${stem} must match the primary exported symbol.`,
      });
    }

    const classExports = exportedClassNames(sourceFile).filter((name) => PASCAL.test(name));
    if (
      classExports.length > 0 &&
      !isRoute &&
      !isTestFile(file) &&
      stem !== "index" &&
      (!PASCAL.test(stem) || !classExports.includes(stem)) &&
      !findException(policy.approvedNameExceptions, file, "NAME-EXPORT-AGREEMENT", stem)
    ) {
      diagnostics.push({
        rule: "NAME-EXPORT-AGREEMENT",
        severity: "error",
        file,
        line: null,
        target: classExports[0] ?? null,
        symbol: stem,
        reason: `PascalCase class export ${classExports[0]} requires a matching PascalCase implementation filename.`,
      });
    }

    if (hasDefaultExport(sourceFile) && !findException(policy.frameworkExceptions, file, "NAME-DEFAULT-EXPORT")) {
      diagnostics.push({
        rule: "NAME-DEFAULT-EXPORT",
        severity: "error",
        file,
        line: 1,
        target: "default",
        symbol: "default",
        reason: "Named exports are required except for documented framework defaults.",
      });
    }

    const visit = (node: ts.Node): void => {
      if (ts.isInterfaceDeclaration(node) && node.name.text.startsWith("I") && PASCAL.test(node.name.text.slice(1))) {
        diagnostics.push({
          rule: "NAME-INTERFACE-PREFIX",
          severity: "error",
          file,
          line: lineOf(sourceFile, node),
          target: node.name.text,
          symbol: node.name.text,
          reason: "Interface names must not use an I prefix.",
        });
      }
      if (ts.isClassDeclaration(node) && node.name && !PASCAL.test(node.name.text)) {
        diagnostics.push({
          rule: "NAME-CLASS",
          severity: "error",
          file,
          line: lineOf(sourceFile, node),
          target: node.name.text,
          symbol: node.name.text,
          reason: "Class names must be PascalCase.",
        });
      }
      if (ts.isFunctionDeclaration(node) && node.name && !CAMEL.test(node.name.text) && !PASCAL.test(node.name.text) && !HOOK.test(node.name.text)) {
        diagnostics.push({
          rule: "NAME-FUNCTION",
          severity: "error",
          file,
          line: lineOf(sourceFile, node),
          target: node.name.text,
          symbol: node.name.text,
          reason: "Function names must be camelCase, except PascalCase components.",
        });
      }
      if (ts.isImportDeclaration(node) && node.importClause && !node.importClause.isTypeOnly) {
        const clause = node.importClause;
        const named = clause.namedBindings && ts.isNamedImports(clause.namedBindings) ? clause.namedBindings.elements : [];
        const typeOnlyNamed = named.length > 0 && named.every((element) => element.isTypeOnly) && !clause.name;
        if (typeOnlyNamed) {
          diagnostics.push({
            rule: "NAME-IMPORT-TYPE",
            severity: "error",
            file,
            line: lineOf(sourceFile, node),
            target: ts.isStringLiteral(node.moduleSpecifier) ? node.moduleSpecifier.text : null,
            symbol: named.map((element) => element.name.text).join(","),
            reason: "Type-only imports must use import type.",
          });
        }
      }
      ts.forEachChild(node, visit);
    };
    visit(sourceFile);

    void base;
  }

  return diagnostics;
}
