import ts from "typescript";
import type { Diagnostic } from "./diagnostics.mts";
import {
  expandPlatformVariants,
  getSourceFile,
  isExternalLibraryImport,
  lineOf,
  resolveModule,
  resolvePlatformSpecificFallback,
  resolvedPathMatchesSpecifierCase,
  type ProjectFiles,
} from "./typescript-project.mts";

export type ImportKind = "static" | "type-only" | "re-export" | "dynamic" | "require";

export type GraphEdge = {
  from: string;
  to: string;
  specifier: string;
  kind: ImportKind;
  line: number;
};

export type GraphResult = {
  edges: GraphEdge[];
  adjacency: Map<string, Set<string>>;
  reviewDiagnostics: Diagnostic[];
};

const ASSET_EXTENSION = /\.(?:png|jpe?g|gif|webp|svg|bmp|ico|ttf|otf|woff2?|mp3|mp4|wav|aac)$/i;

function isStringLiteralLike(node: ts.Node | undefined): node is ts.StringLiteralLike {
  return Boolean(node && (ts.isStringLiteral(node) || ts.isNoSubstitutionTemplateLiteral(node)));
}

function isInternalSpecifier(specifier: string): boolean {
  return specifier.startsWith(".") || specifier.startsWith("@/");
}

function isAssetSpecifier(specifier: string): boolean {
  return ASSET_EXTENSION.test(specifier);
}

function addResolvedEdges(
  project: ProjectFiles,
  edges: GraphEdge[],
  diagnostics: Diagnostic[],
  from: string,
  specifier: string,
  kind: ImportKind,
  line: number,
): void {
  const resolved = resolveModule(project, specifier, from);
  const platformFallback = resolved ? null : resolvePlatformSpecificFallback(project, specifier, from);
  const targetPath = resolved ?? platformFallback;

  if (!targetPath) {
    if (
      !isInternalSpecifier(specifier) ||
      isAssetSpecifier(specifier) ||
      isExternalLibraryImport(project, specifier, from)
    ) {
      return;
    }
    diagnostics.push({
      rule: "ARCH-UNRESOLVED",
      severity: "error",
      file: from,
      line,
      target: specifier,
      symbol: specifier,
      reason: `Internal module reference ${specifier} could not be resolved.`,
    });
    return;
  }

  if (
    isInternalSpecifier(specifier) &&
    !isAssetSpecifier(specifier) &&
    !resolvedPathMatchesSpecifierCase(project.projectRoot, specifier, targetPath)
  ) {
    diagnostics.push({
      rule: "ARCH-UNRESOLVED",
      severity: "error",
      file: from,
      line,
      target: specifier,
      symbol: specifier,
      reason: `Internal module reference ${specifier} does not match the on-disk filename casing of ${targetPath}.`,
    });
    return;
  }

  const variants = expandPlatformVariants(project.projectRoot, targetPath);
  const targets = variants.length > 0 ? variants : [targetPath];
  for (const target of targets) {
    edges.push({ from, to: target, specifier, kind, line });
  }
}

export function buildModuleGraph(project: ProjectFiles): GraphResult {
  const edges: GraphEdge[] = [];
  const reviewDiagnostics: Diagnostic[] = [];

  for (const relative of project.sourceFiles) {
    const sourceFile = getSourceFile(project, relative);
    if (!sourceFile) {
      continue;
    }

    const visit = (node: ts.Node): void => {
      if (ts.isImportDeclaration(node) && ts.isStringLiteral(node.moduleSpecifier)) {
        const typeOnly = Boolean(node.importClause?.isTypeOnly);
        addResolvedEdges(
          project,
          edges,
          reviewDiagnostics,
          relative,
          node.moduleSpecifier.text,
          typeOnly ? "type-only" : "static",
          lineOf(sourceFile, node),
        );
      } else if (ts.isExportDeclaration(node) && node.moduleSpecifier && ts.isStringLiteral(node.moduleSpecifier)) {
        addResolvedEdges(
          project,
          edges,
          reviewDiagnostics,
          relative,
          node.moduleSpecifier.text,
          node.isTypeOnly ? "type-only" : "re-export",
          lineOf(sourceFile, node),
        );
      } else if (ts.isImportEqualsDeclaration(node) && ts.isExternalModuleReference(node.moduleReference)) {
        const expression = node.moduleReference.expression;
        if (isStringLiteralLike(expression)) {
          addResolvedEdges(project, edges, reviewDiagnostics, relative, expression.text, "require", lineOf(sourceFile, node));
        }
      } else if (ts.isCallExpression(node)) {
        const isDynamicImport = node.expression.kind === ts.SyntaxKind.ImportKeyword;
        const isRequire = ts.isIdentifier(node.expression) && node.expression.text === "require";
        if (isDynamicImport || isRequire) {
          const argument = node.arguments[0];
          if (isStringLiteralLike(argument)) {
            addResolvedEdges(
              project,
              edges,
              reviewDiagnostics,
              relative,
              argument.text,
              isDynamicImport ? "dynamic" : "require",
              lineOf(sourceFile, node),
            );
          } else {
            reviewDiagnostics.push({
              rule: "ARCH-DYNAMIC-NONLITERAL",
              severity: "review",
              file: relative,
              line: lineOf(sourceFile, node),
              target: null,
              symbol: isDynamicImport ? "import()" : "require()",
              reason: "Nonliteral dynamic import or require must be reviewed because the target cannot be resolved statically.",
            });
          }
        }
      }
      ts.forEachChild(node, visit);
    };

    visit(sourceFile);
  }

  const adjacency = new Map<string, Set<string>>();
  for (const file of project.sourceFiles) {
    adjacency.set(file, new Set());
  }
  for (const edge of edges) {
    if (!adjacency.has(edge.from)) {
      adjacency.set(edge.from, new Set());
    }
    adjacency.get(edge.from)!.add(edge.to);
    if (!adjacency.has(edge.to)) {
      adjacency.set(edge.to, new Set());
    }
  }

  edges.sort((left, right) => {
    return (
      left.from.localeCompare(right.from) ||
      left.to.localeCompare(right.to) ||
      left.line - right.line ||
      left.kind.localeCompare(right.kind)
    );
  });

  return { edges, adjacency, reviewDiagnostics };
}
