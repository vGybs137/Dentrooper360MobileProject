import path from "node:path";
import ts from "typescript";
import type { Diagnostic } from "../lib/diagnostics.mts";
import { collectFunctionMetrics, countNcloc } from "../lib/metrics.mts";
import { fileStem, isTestFile } from "../lib/paths.mts";
import { findException, type LoadedPolicy } from "../lib/policy.mts";
import { getSourceFile, loadProject, lineOf } from "../lib/typescript-project.mts";

function isExported(node: ts.Node): boolean {
  return Boolean(
    ts.canHaveModifiers(node) &&
      ts.getModifiers(node)?.some((modifier) => modifier.kind === ts.SyntaxKind.ExportKeyword),
  );
}

function isDefault(node: ts.Node): boolean {
  return Boolean(
    ts.canHaveModifiers(node) &&
      ts.getModifiers(node)?.some((modifier) => modifier.kind === ts.SyntaxKind.DefaultKeyword),
  );
}

type RuntimeExport = {
  name: string;
  kind: "component" | "hook" | "function" | "class" | "store" | "value";
  line: number;
};

function classifyExport(name: string): RuntimeExport["kind"] {
  if (/^use[A-Z][A-Za-z0-9]*Store$/.test(name)) {
    return "store";
  }
  if (name.startsWith("use") && name.length > 3 && name[3] === name[3]?.toUpperCase()) {
    return "hook";
  }
  if (name.endsWith("Store")) {
    return "store";
  }
  if (/^[A-Z][A-Z0-9_]*$/.test(name)) {
    return "value";
  }
  if (/^[A-Z]/.test(name)) {
    return "component";
  }
  return "function";
}

function capitalize(value: string): string {
  return value.length === 0 ? value : `${value[0].toUpperCase()}${value.slice(1)}`;
}

// file-responsibilities.md: a store file may export its tightly coupled selector hooks and actions.
function isStoreModule(stem: string, runtimeExports: RuntimeExport[]): boolean {
  return stem.endsWith("Store") && runtimeExports.some((item) => item.kind === "store" && item.name === `use${capitalize(stem)}`);
}

// file-responsibilities.md: shared policy constants live in a descriptive name.constants.ts collection.
function isConstantsModule(stem: string, runtimeExports: RuntimeExport[]): boolean {
  return (
    stem.endsWith(".constants") &&
    runtimeExports.length > 0 &&
    runtimeExports.every((item) => /^[A-Z][A-Z0-9_]*$/.test(item.name))
  );
}

// A context or provider file may export the context/provider component and its single accessor hook.
function isContextModule(stem: string, runtimeExports: RuntimeExport[]): boolean {
  if (!/(?:Context|Provider)$/.test(stem) || runtimeExports.length !== 2) {
    return false;
  }
  const component = runtimeExports.find((item) => item.kind === "component");
  const hook = runtimeExports.find((item) => item.kind === "hook");
  return component?.name === stem && hook !== undefined;
}

function collectRuntimeExports(sourceFile: ts.SourceFile): RuntimeExport[] {
  const exportsFound: RuntimeExport[] = [];
  for (const statement of sourceFile.statements) {
    if (ts.isExportAssignment(statement)) {
      exportsFound.push({ name: "default", kind: "value", line: lineOf(sourceFile, statement) });
      continue;
    }
    if (!isExported(statement) && !isDefault(statement)) {
      continue;
    }
    if (ts.isFunctionDeclaration(statement)) {
      if (!statement.body) {
        continue;
      }
      const name = statement.name?.text ?? "default";
      exportsFound.push({ name, kind: classifyExport(name), line: lineOf(sourceFile, statement) });
    } else if (ts.isClassDeclaration(statement)) {
      const name = statement.name?.text ?? "default";
      exportsFound.push({ name, kind: "class", line: lineOf(sourceFile, statement) });
    } else if (ts.isVariableStatement(statement)) {
      for (const declaration of statement.declarationList.declarations) {
        if (ts.isIdentifier(declaration.name)) {
          exportsFound.push({
            name: declaration.name.text,
            kind: classifyExport(declaration.name.text),
            line: lineOf(sourceFile, declaration),
          });
        }
      }
    }
  }
  return exportsFound;
}

function barrelHasImplementation(sourceFile: ts.SourceFile): boolean {
  return sourceFile.statements.some((statement) => {
    return !(
      ts.isExportDeclaration(statement) ||
      ts.isImportDeclaration(statement) ||
      ts.isEmptyStatement(statement) ||
      ts.isInterfaceDeclaration(statement) ||
      ts.isTypeAliasDeclaration(statement)
    );
  });
}

export function analyzeResponsibilities(loaded: LoadedPolicy): Diagnostic[] {
  const { projectRoot, policy } = loaded;
  const project = loadProject(projectRoot, policy.sourceRoot);
  const diagnostics: Diagnostic[] = [];
  const thresholds = policy.responsibilities;

  for (const file of project.sourceFiles) {
    if (isTestFile(file)) {
      continue;
    }
    const sourceFile = getSourceFile(project, file);
    if (!sourceFile) {
      continue;
    }

    const base = path.posix.basename(file);
    const isBarrel = !file.startsWith("src/app/") && (base === "index.ts" || base === "index.tsx");
    const isRoute = file.startsWith("src/app/");

    if (isBarrel) {
      if (barrelHasImplementation(sourceFile)) {
        diagnostics.push({
          rule: "RESP-BARREL-IMPLEMENTATION",
          severity: "error",
          file,
          line: 1,
          target: null,
          symbol: null,
          reason: "Public barrels must not contain implementation logic.",
        });
      }
      for (const statement of sourceFile.statements) {
        if (ts.isExportDeclaration(statement) && !statement.exportClause) {
          diagnostics.push({
            rule: "RESP-WILDCARD-EXPORT",
            severity: "error",
            file,
            line: lineOf(sourceFile, statement),
            target: null,
            symbol: null,
            reason: "Wildcard exports are prohibited.",
          });
        }
      }
      continue;
    }

    const runtimeExports = collectRuntimeExports(sourceFile);
    const components = runtimeExports.filter((item) => item.kind === "component");
    const hooks = runtimeExports.filter((item) => item.kind === "hook");
    const stores = runtimeExports.filter((item) => item.kind === "store");
    const classes = runtimeExports.filter((item) => item.kind === "class");
    const stem = fileStem(file);
    const isStoreFile = isStoreModule(stem, runtimeExports);

    const primaryCount =
      stores.length > 0 || isContextModule(stem, runtimeExports) || isConstantsModule(stem, runtimeExports)
        ? 1
        : classes.length === 1 && runtimeExports.every((item) => item.kind === "class" || item.name === classes[0].name)
          ? 1
          : runtimeExports.filter((item) => item.name !== "default" || !isRoute).length;

    const exportList = runtimeExports.map((item) => item.name).join(",");
    if (primaryCount > 1 && !findException(policy.exceptions, file, "RESP-MULTI-EXPORT", exportList)) {
      diagnostics.push({
        rule: "RESP-MULTI-EXPORT",
        severity: "error",
        file,
        line: runtimeExports[1]?.line ?? 1,
        target: exportList,
        symbol: exportList,
        reason: "Implementation files must have one primary runtime export, except documented store, class, and framework cases.",
      });
    }

    if (components.length > 1) {
      diagnostics.push({
        rule: "RESP-MULTI-COMPONENT",
        severity: "error",
        file,
        line: components[1].line,
        target: components.map((item) => item.name).join(","),
        symbol: components.map((item) => item.name).join(","),
        reason: "A file must not export multiple independent React components.",
      });
    }

    if (hooks.length > 1 && !isStoreFile) {
      diagnostics.push({
        rule: "RESP-MULTI-HOOK",
        severity: "error",
        file,
        line: hooks[1].line,
        target: hooks.map((item) => item.name).join(","),
        symbol: hooks.map((item) => item.name).join(","),
        reason: "A file must not export multiple independent custom hooks.",
      });
    }

    if (
      runtimeExports.some((item) => item.name === "default") &&
      !findException(policy.frameworkExceptions, file, "RESP-DEFAULT-EXPORT")
    ) {
      diagnostics.push({
        rule: "RESP-DEFAULT-EXPORT",
        severity: "error",
        file,
        line: 1,
        target: "default",
        symbol: "default",
        reason: "Default exports are limited to documented framework requirements.",
      });
    }

    const ncloc = countNcloc(sourceFile.text);
    if (ncloc > thresholds.nclocWarning) {
      diagnostics.push({
        rule: ncloc > thresholds.nclocHardLimit ? "RESP-NCLOC-HARD" : "RESP-NCLOC-WARN",
        severity: ncloc > thresholds.nclocHardLimit ? "error" : "warning",
        file,
        line: 1,
        target: null,
        symbol: "ncloc",
        metric: ncloc,
        reason: `File has ${ncloc} non-comment non-blank lines.`,
      });
    }

    for (const metric of collectFunctionMetrics(sourceFile)) {
      if (metric.ncloc > thresholds.functionNclocReview) {
        diagnostics.push({
          rule: "RESP-FUNCTION-LENGTH",
          severity: "review",
          file,
          line: metric.line,
          target: metric.name,
          symbol: metric.name,
          metric: metric.ncloc,
          reason: `Function ${metric.name} has ${metric.ncloc} lines and requires review.`,
        });
      }
      if (metric.complexity > thresholds.complexityReview) {
        diagnostics.push({
          rule: "RESP-COMPLEXITY",
          severity: "review",
          file,
          line: metric.line,
          target: metric.name,
          symbol: `${metric.name}:complexity`,
          metric: metric.complexity,
          reason: `Function ${metric.name} has cyclomatic complexity ${metric.complexity} and requires review.`,
        });
      }
    }

    const primarySymbol = runtimeExports[0]?.name ?? null;
    if (
      runtimeExports.length === 1 &&
      ncloc > thresholds.nclocWarning &&
      !findException(policy.exceptions, file, "RESP-SEMANTIC-REVIEW", primarySymbol)
    ) {
      diagnostics.push({
        rule: "RESP-SEMANTIC-REVIEW",
        severity: "review",
        file,
        line: 1,
        target: primarySymbol,
        symbol: "cohesion",
        reason: "File size indicates a semantic cohesion review is required; automation cannot prove single responsibility.",
      });
    }
  }

  return diagnostics;
}
