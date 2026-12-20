import ts from "typescript";

export function countNcloc(sourceText: string): number {
  let count = 0;
  let inBlockComment = false;
  for (const rawLine of sourceText.split(/\r?\n/)) {
    let line = rawLine;
    if (inBlockComment) {
      const end = line.indexOf("*/");
      if (end === -1) {
        continue;
      }
      line = line.slice(end + 2);
      inBlockComment = false;
    }
    line = line.replace(/\/\*.*?\*\//g, "");
    const blockStart = line.indexOf("/*");
    if (blockStart !== -1) {
      line = line.slice(0, blockStart);
      inBlockComment = true;
    }
    const withoutLineComment = line.replace(/\/\/.*$/, "").trim();
    if (withoutLineComment.length > 0) {
      count += 1;
    }
  }
  return count;
}

function functionName(node: ts.FunctionLikeDeclaration, sourceFile: ts.SourceFile): string {
  if (node.name && ts.isIdentifier(node.name)) {
    return node.name.text;
  }
  if (ts.isVariableDeclaration(node.parent) && ts.isIdentifier(node.parent.name)) {
    return node.parent.name.text;
  }
  return `<anonymous@${sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile)).line + 1}>`;
}

function cyclomaticComplexity(node: ts.Node): number {
  let complexity = 1;
  const visit = (current: ts.Node): void => {
    switch (current.kind) {
      case ts.SyntaxKind.IfStatement:
      case ts.SyntaxKind.ForStatement:
      case ts.SyntaxKind.ForInStatement:
      case ts.SyntaxKind.ForOfStatement:
      case ts.SyntaxKind.WhileStatement:
      case ts.SyntaxKind.DoStatement:
      case ts.SyntaxKind.CaseClause:
      case ts.SyntaxKind.CatchClause:
      case ts.SyntaxKind.ConditionalExpression:
        complexity += 1;
        break;
      case ts.SyntaxKind.BinaryExpression: {
        const operator = (current as ts.BinaryExpression).operatorToken.kind;
        if (
          operator === ts.SyntaxKind.AmpersandAmpersandToken ||
          operator === ts.SyntaxKind.BarBarToken ||
          operator === ts.SyntaxKind.QuestionQuestionToken
        ) {
          complexity += 1;
        }
        break;
      }
      default:
        break;
    }
    ts.forEachChild(current, visit);
  };
  if ("body" in node && node.body) {
    visit(node.body as ts.Node);
  }
  return complexity;
}

export type FunctionMetric = {
  name: string;
  line: number;
  ncloc: number;
  complexity: number;
};

export function collectFunctionMetrics(sourceFile: ts.SourceFile): FunctionMetric[] {
  const metrics: FunctionMetric[] = [];

  const visit = (node: ts.Node): void => {
    if (
      ts.isFunctionDeclaration(node) ||
      ts.isMethodDeclaration(node) ||
      ts.isFunctionExpression(node) ||
      ts.isArrowFunction(node) ||
      ts.isConstructorDeclaration(node)
    ) {
      const start = sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile)).line;
      const end = sourceFile.getLineAndCharacterOfPosition(node.getEnd()).line;
      const text = sourceFile.text.slice(node.getStart(sourceFile), node.getEnd());
      metrics.push({
        name: functionName(node, sourceFile),
        line: start + 1,
        ncloc: countNcloc(text) || end - start + 1,
        complexity: cyclomaticComplexity(node),
      });
    }
    ts.forEachChild(node, visit);
  };

  visit(sourceFile);
  return metrics;
}
