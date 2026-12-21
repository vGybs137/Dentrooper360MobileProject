import crypto from "node:crypto";
import fs from "node:fs";
import path from "node:path";
import { loadJson } from "./load-json.mts";
import { toPosix } from "./paths.mts";

export type AllowedTypeOnlyEdge = {
  from: string;
  to: string;
};

export type ExceptionRecord = {
  path: string;
  rule: string;
  justification: string;
  approver: string;
  expiresOn: string | null;
  removalCondition: string;
  symbol?: string;
  contentSha256?: string;
  reassessmentTrigger?: string;
  allowedTypeOnlyEdges?: AllowedTypeOnlyEdge[];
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

export function computeNormalizedFileSha256(absolutePath: string): string {
  const normalized = fs.readFileSync(absolutePath, "utf8").replace(/\r\n/g, "\n");
  return crypto.createHash("sha256").update(normalized, "utf8").digest("hex");
}

function assertFrameworkException(record: ExceptionRecord, today: string): string | null {
  if (!record.path || !record.rule || !record.justification || !record.approver || !record.removalCondition) {
    return `Framework exception for rule ${record.rule ?? "(missing)"} is missing path, rule, justification, approver, or removalCondition.`;
  }
  if (
    record.path.includes("*") &&
    !record.path.startsWith("src/app/**") &&
    !record.path.startsWith("src/core/database/models/**") &&
    !record.path.startsWith("**/*.")
  ) {
    return `Framework exception path ${record.path} uses an unsupported wildcard.`;
  }
  if (record.expiresOn && record.expiresOn < today) {
    return `Framework exception ${record.rule} for ${record.path} expired on ${record.expiresOn}.`;
  }
  return null;
}

function assertCodeException(record: ExceptionRecord, projectRoot: string, today: string): string | null {
  if (!record.path || !record.rule || !record.justification || !record.approver || !record.removalCondition) {
    return `Exception for rule ${record.rule ?? "(missing)"} is missing path, rule, justification, approver, or removalCondition.`;
  }
  if (record.path.includes("*")) {
    return `Exception ${record.rule} for ${record.path} must target an exact file path; wildcards are not permitted in code exceptions.`;
  }
  if (record.expiresOn && record.expiresOn < today) {
    return `Exception ${record.rule} for ${record.path} expired on ${record.expiresOn}.`;
  }
  if (!record.reassessmentTrigger || !record.contentSha256) {
    return `Exception ${record.rule} for ${record.path} is missing contentSha256 or reassessmentTrigger required for change reassessment.`;
  }
  if (record.rule === "ARCH-CYCLE") {
    if (!Array.isArray(record.allowedTypeOnlyEdges) || record.allowedTypeOnlyEdges.length === 0) {
      return `ARCH-CYCLE exception for ${record.path} must declare explicit allowedTypeOnlyEdges.`;
    }
    for (const edge of record.allowedTypeOnlyEdges) {
      if (!edge.from || !edge.to || toPosix(edge.from) !== toPosix(record.path)) {
        return `ARCH-CYCLE exception for ${record.path} has invalid allowedTypeOnlyEdges entry ${edge.from ?? "(missing)"} -> ${edge.to ?? "(missing)"}.`;
      }
    }
  }

  const absoluteFile = path.join(projectRoot, record.path);
  if (!fs.existsSync(absoluteFile)) {
    return `Exception ${record.rule} references missing file ${record.path}; remove or update the exception after maintainer review.`;
  }
  const actualSha = computeNormalizedFileSha256(absoluteFile);
  if (actualSha !== record.contentSha256) {
    return `Exception ${record.rule} for ${record.path} requires reassessment because file contents changed (expected sha256 ${record.contentSha256}, actual ${actualSha}). Removal condition: ${record.removalCondition}`;
  }
  return null;
}

export function loadPolicy(projectRoot: string, today = new Date().toISOString().slice(0, 10)): LoadedPolicy {
  const policy = loadJson<ArchitecturePolicy>(path.join(projectRoot, "architecture-policy.json"));
  const ownerMapPath = path.join(projectRoot, "architecture-owner-map.json");
  const ownerMap = loadJson<OwnerMapFile>(ownerMapPath).owners;
  const problems: string[] = [];

  if (policy.legacyRoots.length > 0) {
    problems.push(
      `Retired migration accommodation: legacyRoots must be empty in permanent enforcement mode (found: ${policy.legacyRoots.join(", ")}).`,
    );
  }
  if (policy.legacyGlobalBarrels.length > 0) {
    problems.push(
      `Retired migration accommodation: legacyGlobalBarrels must be empty in permanent enforcement mode (found: ${policy.legacyGlobalBarrels.join(", ")}).`,
    );
  }
  if (Object.keys(ownerMap).length > 0) {
    problems.push(
      "Retired migration accommodation: architecture-owner-map.json owners must remain empty now that legacy roots have been removed.",
    );
  }

  for (const record of policy.frameworkExceptions) {
    const problem = assertFrameworkException(record, today);
    if (problem) {
      problems.push(problem);
    }
  }

  for (const record of [...policy.exceptions, ...policy.approvedNameExceptions]) {
    const problem = assertCodeException(record, projectRoot, today);
    if (problem) {
      problems.push(problem);
    }
  }

  if (problems.length > 0) {
    throw new Error(problems.join("\n"));
  }

  return { projectRoot, policy, ownerMap: {} };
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
    if (record.symbol && (!symbol || record.symbol !== symbol)) {
      return false;
    }
    return true;
  });
}
