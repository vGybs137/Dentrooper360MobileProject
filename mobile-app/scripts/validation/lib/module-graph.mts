import ts from "typescript";
import type { Diagnostic } from "./diagnostics.mts";
import { expandPlatformVariants, getSourceFile, lineOf, resolveModule, type ProjectFiles } from "./typescript-project.mts";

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

function isStringLiteralLike(node: ts.Node | undefined): node is ts.StringLiteralLike {
  return Boolean(node && (ts.isStringLiteral(node) || ts.isNoSubstitutionTemplateLiteral(node)));
}

function addResolvedEdges(
  project: ProjectFiles,
  edges: GraphEdge[],
  from: string,
  specifier: string,
  kind: ImportKind,
  line: number,
): void {
  const resolved = resolveModule(project, specifier, from);
  if (!resolved) {
    return;
  }
  const variants = expandPlatformVariants(project.projectRoot, resolved);
  const targets = variants.length > 0 ? variants : [resolved];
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
          relative,
          node.moduleSpecifier.text,
          typeOnly ? "type-only" : "static",
          lineOf(sourceFile, node),
        );
      } else if (ts.isExportDeclaration(node) && node.moduleSpecifier && ts.isStringLiteral(node.moduleSpecifier)) {
        addResolvedEdges(
          project,
          edges,
          relative,
          node.moduleSpecifier.text,
          node.isTypeOnly ? "type-only" : "re-export",
          lineOf(sourceFile, node),
        );
      } else if (ts.isImportEqualsDeclaration(node) && ts.isExternalModuleReference(node.moduleReference)) {
        const expression = node.moduleReference.expression;
        if (isStringLiteralLike(expression)) {
          addResolvedEdges(project, edges, relative, expression.text, "require", lineOf(sourceFile, node));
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
