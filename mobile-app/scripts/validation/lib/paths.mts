import path from "node:path";

export function toPosix(value: string): string {
  return value.replaceAll("\\", "/");
}

export function normalizeRelative(root: string, absolutePath: string): string {
  return toPosix(path.relative(root, absolutePath));
}

export function stripExtension(filePath: string): string {
  return filePath.replace(/\.(?:[cm]?[jt]sx?|json|svg)$/i, "");
}

export function stripPlatformSuffix(filePath: string): string {
  return filePath.replace(/\.(?:ios|android|native|web)(?=\.[^.]+$)/, "");
}

export function isSourceFile(filePath: string): boolean {
  return /\.(?:[cm]?[jt]sx?)$/i.test(filePath);
}

export function isDeclarationFile(filePath: string): boolean {
  return filePath.endsWith(".d.ts");
}

export function isTestFile(filePath: string): boolean {
  return /\.test\.(?:[cm]?[jt]sx?)$/i.test(filePath);
}

export function directoryName(filePath: string): string {
  return toPosix(path.posix.dirname(filePath));
}

export function fileStem(filePath: string): string {
  const base = path.posix.basename(stripPlatformSuffix(filePath));
  return base.replace(/\.(?:[cm]?[jt]sx?|d\.ts)$/i, "").replace(/\.test$/i, "");
}
