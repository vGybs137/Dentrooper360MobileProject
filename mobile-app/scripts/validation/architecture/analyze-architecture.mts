import path from "node:path";
import ts from "typescript";
import type { Diagnostic } from "../lib/diagnostics.mts";
import { buildModuleGraph } from "../lib/module-graph.mts";
import {
  isPublicEntry,
  layerKey,
  resolveOwner,
  type OwnerInfo,
} from "../lib/owners.mts";
import { toPosix } from "../lib/paths.mts";
import { findException, type LoadedPolicy } from "../lib/policy.mts";
import { stronglyConnectedComponents } from "../lib/tarjan.mts";
import { getSourceFile, loadProject, lineOf } from "../lib/typescript-project.mts";

function isAllowedLayerDependency(from: OwnerInfo, to: OwnerInfo, policy: LoadedPolicy["policy"]): boolean {
  if (from.id === to.id) {
    return true;
  }
  if (to.kind === "external") {
    return true;
  }
  if (from.kind === "features" && to.kind === "features") {
    return (policy.featureAllowlist[from.feature ?? ""] ?? []).includes(to.feature ?? "");
  }
  if (from.kind === "core" && to.kind === "core") {
    return (policy.coreAllowlist[from.coreModule ?? ""] ?? []).includes(to.coreModule ?? "");
  }
  const allowed = policy.layerAllowlist[layerKey(from)] ?? [];
  if (to.kind === "features") {
    return allowed.includes("features");
  }
  if (to.kind === "core") {
    return allowed.includes("core");
  }
  return allowed.includes(to.id);
}

function isRouteFile(filePath: string, policy: LoadedPolicy["policy"]): boolean {
  return policy.routeRoots.some((root) => filePath === root || filePath.startsWith(`${root}/`));
}

function barrelHasImplementation(sourceFile: ts.SourceFile): boolean {
  return sourceFile.statements.some((statement) => {
    if (ts.isExportDeclaration(statement) || ts.isImportDeclaration(statement) || ts.isExportAssignment(statement)) {
      return false;
    }
    if (ts.isEmptyStatement(statement) || ts.isInterfaceDeclaration(statement) || ts.isTypeAliasDeclaration(statement)) {
      return false;
    }
    return true;
  });
}

export function analyzeArchitecture(loaded: LoadedPolicy): Diagnostic[] {
  const { projectRoot, policy, ownerMap } = loaded;
  const project = loadProject(projectRoot, policy.sourceRoot);
  const graph = buildModuleGraph(project);
  const diagnostics: Diagnostic[] = [...graph.reviewDiagnostics];
  const sourceRootAbsolute = path.join(projectRoot, policy.sourceRoot);

  const roots = new Set<string>();
  for (const file of project.sourceFiles) {
    const relative = file.slice(policy.sourceRoot.length + 1);
    const root = relative.split("/")[0];
    if (root) {
      roots.add(root);
    }
  }

  for (const root of [...roots].sort()) {
    if (policy.targetRoots.includes(root) || policy.legacyRoots.includes(root)) {
      continue;
    }
    diagnostics.push({
      rule: "ARCH-ROOT",
      severity: "error",
      file: `${policy.sourceRoot}/${root}`,
      line: null,
      target: root,
      symbol: null,
      reason: `Directory src/${root} is not an approved target root or migration legacy root.`,
    });
  }

  for (const file of project.sourceFiles) {
    const owner = resolveOwner(file, policy, ownerMap);
    if (owner.kind === "unknown") {
      diagnostics.push({
        rule: "ARCH-UNMAPPED",
        severity: "error",
        file,
        line: null,
        target: null,
        symbol: null,
        reason: "File is not under an approved target root and has no Phase 0 owner mapping.",
      });
    }

    const sourceFile = getSourceFile(project, file);
    if (!sourceFile) {
      continue;
    }

    const isBarrel =
      !file.startsWith("src/app/") &&
      (path.posix.basename(file) === "index.ts" || path.posix.basename(file) === "index.tsx");
    if (isBarrel) {
      if (barrelHasImplementation(sourceFile)) {
        diagnostics.push({
          rule: "ARCH-BARREL-IMPLEMENTATION",
          severity: "error",
          file,
          line: 1,
          target: null,
          symbol: null,
          reason: "Barrel files must contain explicit re-exports only and no implementation logic.",
        });
      }
      for (const statement of sourceFile.statements) {
        if (ts.isExportDeclaration(statement) && !statement.exportClause) {
          diagnostics.push({
            rule: "ARCH-BARREL-WILDCARD",
            severity: "error",
            file,
            line: lineOf(sourceFile, statement),
            target: statement.moduleSpecifier && ts.isStringLiteral(statement.moduleSpecifier)
              ? statement.moduleSpecifier.text
              : null,
            symbol: null,
            reason: "Wildcard re-exports are prohibited in public barrels.",
          });
        }
      }
    }

    if (isRouteFile(file, policy)) {
      for (const statement of sourceFile.statements) {
        if (!ts.isImportDeclaration(statement) || !ts.isStringLiteral(statement.moduleSpecifier)) {
          continue;
        }
        const specifier = statement.moduleSpecifier.text;
        if (policy.prohibitedRouteImportPatterns.some((pattern) => specifier === pattern || specifier.startsWith(`${pattern}/`))) {
          diagnostics.push({
            rule: "ARCH-ROUTE-INFRASTRUCTURE",
            severity: "error",
            file,
            line: lineOf(sourceFile, statement),
            target: specifier,
            symbol: null,
            reason: "Expo Router files must not import API, database, security, session, or HTTP infrastructure directly.",
          });
        }
      }
    }
  }

  for (const edge of graph.edges) {
    const fromOwner = resolveOwner(edge.from, policy, ownerMap);
    const toOwner = resolveOwner(edge.to, policy, ownerMap);

    if (policy.legacyGlobalBarrels.includes(edge.to)) {
      diagnostics.push({
        rule: "ARCH-LEGACY-BARREL",
        severity: "error",
        file: edge.from,
        line: edge.line,
        target: edge.to,
        symbol: edge.specifier,
        reason: "Imports from legacy global store or constants barrels are prohibited.",
      });
    }

    if (fromOwner.id === toOwner.id && edge.specifier.startsWith("@/") && path.posix.basename(edge.to).startsWith("index.")) {
      diagnostics.push({
        rule: "ARCH-SELF-BARREL",
        severity: "error",
        file: edge.from,
        line: edge.line,
        target: edge.to,
        symbol: edge.specifier,
        reason: "A module must not import through its own public barrel.",
      });
    }

    if (fromOwner.id !== toOwner.id && toOwner.kind !== "external") {
      if (!isAllowedLayerDependency(fromOwner, toOwner, policy)) {
        const rule =
          fromOwner.kind === "features" && toOwner.kind === "features"
            ? "ARCH-FEATURE-DEPENDENCY"
            : fromOwner.kind === "core" && toOwner.kind === "core"
              ? "ARCH-CORE-DEPENDENCY"
              : "ARCH-LAYER";
        diagnostics.push({
          rule,
          severity: "error",
          file: edge.from,
          line: edge.line,
          target: edge.to,
          symbol: edge.specifier,
          reason: `Dependency from ${fromOwner.id} to ${toOwner.id} is not permitted by the architecture allowlists.`,
        });
      }

      const targetIsPublic = isPublicEntry(edge.to, toOwner, policy);
      const targetIsIndex = path.posix.basename(edge.to).startsWith("index.");
      if (!targetIsPublic && (toOwner.kind === "features" || toOwner.kind === "core" || toOwner.kind === "shared" || toOwner.kind === "design-system" || toOwner.kind === "localization" || toOwner.kind === "bootstrap")) {
        diagnostics.push({
          rule: toOwner.kind === "features" ? "ARCH-DEEP-FEATURE" : toOwner.kind === "core" ? "ARCH-DEEP-CORE" : "ARCH-PUBLIC-ENTRY",
          severity: "error",
          file: edge.from,
          line: edge.line,
          target: edge.to,
          symbol: edge.specifier,
          reason: `Cross-module import bypasses the public entry point of ${toOwner.id}.`,
        });
      } else if (!targetIsPublic && targetIsIndex === false && fromOwner.id !== toOwner.id) {
        diagnostics.push({
          rule: "ARCH-PUBLIC-ENTRY",
          severity: "error",
          file: edge.from,
          line: edge.line,
          target: edge.to,
          symbol: edge.specifier,
          reason: `Cross-module import of ${edge.to} does not use a public module entry point.`,
        });
      }

      if (edge.specifier.startsWith(".")) {
        diagnostics.push({
          rule: "ARCH-RELATIVE-ESCAPE",
          severity: "error",
          file: edge.from,
          line: edge.line,
          target: edge.to,
          symbol: edge.specifier,
          reason: "Relative imports must stay inside the owning module; cross-module imports must use the @/ alias.",
        });
      }
    }
  }

  const fileCycles = stronglyConnectedComponents(graph.adjacency);
  for (const component of fileCycles) {
    const componentSet = new Set(component);
    const intraEdges = graph.edges.filter(
      (edge) => componentSet.has(edge.from) && componentSet.has(edge.to),
    );
    const isApprovedTypeOnlyCycle =
      intraEdges.length > 0 &&
      component.every((file) => Boolean(findException(policy.exceptions, file, "ARCH-CYCLE"))) &&
      intraEdges.every((edge) => {
        if (edge.kind !== "type-only") {
          return false;
        }
        const record = findException(policy.exceptions, edge.from, "ARCH-CYCLE");
        return Boolean(
          record?.allowedTypeOnlyEdges?.some(
            (allowed) => allowed.from === edge.from && allowed.to === edge.to,
          ),
        );
      });

    if (isApprovedTypeOnlyCycle) {
      continue;
    }

    diagnostics.push({
      rule: "ARCH-CYCLE",
      severity: "error",
      file: component[0],
      line: null,
      target: component.join(","),
      symbol: component.join(" -> "),
      reason: `Circular dependency detected among: ${component.join(", ")}.`,
    });
  }

  const moduleGraph = new Map<string, Set<string>>();
  for (const edge of graph.edges) {
    const fromOwner = resolveOwner(edge.from, policy, ownerMap).id;
    const toOwner = resolveOwner(edge.to, policy, ownerMap).id;
    if (fromOwner === toOwner || toOwner === "external") {
      continue;
    }
    if (!moduleGraph.has(fromOwner)) {
      moduleGraph.set(fromOwner, new Set());
    }
    moduleGraph.get(fromOwner)!.add(toOwner);
    if (!moduleGraph.has(toOwner)) {
      moduleGraph.set(toOwner, new Set());
    }
  }
  for (const component of stronglyConnectedComponents(moduleGraph)) {
    diagnostics.push({
      rule: "ARCH-MODULE-CYCLE",
      severity: "error",
      file: component[0],
      line: null,
      target: component.join(","),
      symbol: component.join(" -> "),
      reason: `Circular module dependency detected among: ${component.join(", ")}.`,
    });
  }

  void sourceRootAbsolute;
  void toPosix;
  return diagnostics;
}
