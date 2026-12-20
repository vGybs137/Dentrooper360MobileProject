import path from "node:path";
import { loadJson } from "./load-json.mts";
import { toPosix } from "./paths.mts";

export type ExceptionRecord = {
  path: string;
  rule: string;
  justification: string;
  approver: string;
  expiresOn: string | null;
  removalCondition: string;
  symbol?: string;
};

export type ArchitecturePolicy = {
  version: number;
  sourceRoot: string;
  targetRoots: string[];
  legacyRoots: string[];
  features: string[];
  coreModules: string[];
  layerAllowlist: Record<string, string[]>;
  featureAllowlist: Record<string, string[]>;
  coreAllowlist: Record<string, string[]>;
  publicEntryPoints: Record<string, string[]>;
  legacyGlobalBarrels: string[];
  routeRoots: string[];
  prohibitedRouteImportPatterns: string[];
  frameworkExceptions: ExceptionRecord[];
  exceptions: ExceptionRecord[];
  approvedNameExceptions: ExceptionRecord[];
  naming: {
    bannedGenericFilenames: string[];
    bannedGenericTokens: string[];
  };
  responsibilities: {
    nclocWarning: number;
    nclocHardLimit: number;
    functionNclocReview: number;
    complexityReview: number;
  };
};

export type OwnerMapFile = {
  version: number;
  sourceCommit: string;
  owners: Record<string, string>;
};

export type LoadedPolicy = {
  projectRoot: string;
  policy: ArchitecturePolicy;
  ownerMap: Record<string, string>;
};

function assertException(record: ExceptionRecord, today: string): string | null {
  if (!record.path || !record.rule || !record.justification || !record.approver || !record.removalCondition) {
    return `Exception for rule ${record.rule ?? "(missing)"} is missing path, rule, justification, approver, or removalCondition.`;
  }
  if (record.path.includes("*") && !record.path.startsWith("src/app/**") && !record.path.startsWith("src/core/database/models/**") && !record.path.startsWith("**/*.")) {
    return `Exception path ${record.path} uses an unsupported wildcard.`;
  }
  if (record.expiresOn && record.expiresOn < today) {
    return `Exception ${record.rule} for ${record.path} expired on ${record.expiresOn}.`;
  }
  return null;
}

export function loadPolicy(projectRoot: string, today = new Date().toISOString().slice(0, 10)): LoadedPolicy {
  const policy = loadJson<ArchitecturePolicy>(path.join(projectRoot, "architecture-policy.json"));
  const ownerMapPath = path.join(projectRoot, "architecture-owner-map.json");
  const ownerMap = loadJson<OwnerMapFile>(ownerMapPath).owners;
  const problems: string[] = [];

  for (const record of [...policy.frameworkExceptions, ...policy.exceptions, ...policy.approvedNameExceptions]) {
    const problem = assertException(record, today);
    if (problem) {
      problems.push(problem);
    }
  }

  if (problems.length > 0) {
    throw new Error(problems.join("\n"));
  }

  const normalizedOwners: Record<string, string> = {};
  for (const [file, owner] of Object.entries(ownerMap)) {
    normalizedOwners[toPosix(file)] = owner;
  }

  return { projectRoot, policy, ownerMap: normalizedOwners };
}

export function matchPathPattern(filePath: string, pattern: string): boolean {
  const normalized = toPosix(filePath);
  if (pattern.endsWith("/**")) {
    const prefix = pattern.slice(0, -3);
    return normalized === prefix || normalized.startsWith(`${prefix}/`);
  }
  if (pattern.startsWith("**/")) {
    const suffix = pattern.slice(3).replaceAll(".", "\\.").replaceAll("*", "[^/]*");
    return new RegExp(`${suffix}$`).test(normalized);
  }
  return normalized === pattern;
}

export function findException(
  records: ExceptionRecord[],
  filePath: string,
  rule: string,
  symbol?: string | null,
): ExceptionRecord | undefined {
  return records.find((record) => {
    if (record.rule !== rule) {
      return false;
    }
    if (!matchPathPattern(filePath, record.path)) {
      return false;
    }
    if (record.symbol && symbol && record.symbol !== symbol) {
      return false;
    }
    return true;
  });
}
