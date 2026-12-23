export type AuditSeverity = "info" | "low" | "moderate" | "high" | "critical";

export type AuditExecutionPlane =
  | "mobile-runtime"
  | "build-prebuild"
  | "dev-cli"
  | "ci-lint";

export interface AllowedPropagatedPackage {
  readonly version: string;
  readonly isDirect: boolean;
  readonly inProductionDependencies: boolean;
  readonly nodePaths: readonly string[];
}

export interface ReviewedDependencyEdge {
  readonly from: string;
  readonly to: string;
}

export interface EnforcedAuditExposure {
  readonly isDirect: boolean;
  readonly inProductionDependencies: boolean;
  readonly allowedNodePaths: readonly string[];
  readonly allowedPropagatedPackages: Readonly<Record<string, AllowedPropagatedPackage>>;
  readonly allowedDependencyEdges: readonly ReviewedDependencyEdge[];
}

export interface ManualVerificationEvidence {
  readonly bundledInProductionApp: boolean;
  readonly runtimeReachable: boolean;
  readonly executionPlanes: readonly AuditExecutionPlane[];
  readonly evidenceDate: string;
  readonly verificationMethod: string;
  readonly verificationSummary: string;
  readonly reassessmentTriggers: readonly string[];
}

export interface AuditExceptionApproval {
  readonly status: "proposed" | "approved";
  readonly approved: boolean;
  readonly approvedBy: string | null;
  readonly approvedOn: string | null;
  readonly decisionReference: string;
}

export interface AuditExceptionRecord {
  readonly ghsaId: string;
  readonly packageName: string;
  readonly installedVersion: string;
  readonly dependencyChains: readonly string[];
  readonly severity: Exclude<AuditSeverity, "info">;
  readonly enforcedExposure: EnforcedAuditExposure;
  readonly manualVerificationEvidence: ManualVerificationEvidence;
  readonly remediationUnavailableReason: string;
  readonly compensatingControls: readonly string[];
  readonly approval: AuditExceptionApproval;
  readonly reviewedOn: string;
  readonly expiresOn: string;
  readonly removalCondition: string;
}

export interface AuditExceptionPolicy {
  readonly version: 1;
  readonly maxExceptionWindowDays: number;
  readonly exceptions: readonly AuditExceptionRecord[];
}

export interface LockfilePackageEntry {
  readonly name?: string;
  readonly version?: string;
  readonly dev?: boolean;
  readonly optional?: boolean;
  readonly devOptional?: boolean;
  readonly peer?: boolean;
  readonly link?: boolean;
  readonly dependencies?: Readonly<Record<string, string>>;
  readonly devDependencies?: Readonly<Record<string, string>>;
  readonly optionalDependencies?: Readonly<Record<string, string>>;
  readonly peerDependencies?: Readonly<Record<string, string>>;
  readonly peerDependenciesMeta?: Readonly<Record<string, { readonly optional?: boolean }>>;
}

export interface NpmLockfile {
  readonly lockfileVersion?: number;
  readonly packages?: Readonly<Record<string, LockfilePackageEntry>>;
}

export interface NpmAuditCommandExecution {
  readonly status: number | null;
  readonly signal: NodeJS.Signals | null;
  readonly stdout: string;
  readonly stderr: string;
  readonly errorMessage?: string;
}

export type AuditPolicyViolationRule =
  | "AUDIT-EXEC-FAILURE"
  | "AUDIT-MALFORMED-OUTPUT"
  | "AUDIT-REPORT-INCONSISTENT"
  | "AUDIT-POLICY-INVALID"
  | "AUDIT-EXCEPTION-EXPIRED"
  | "AUDIT-EXCEPTION-OBSOLETE"
  | "AUDIT-EXCEPTION-UNAPPROVED"
  | "AUDIT-UNEXEMPTED-ADVISORY"
  | "AUDIT-UNREVIEWED-VERSION"
  | "AUDIT-UNEXPECTED-EXPOSURE"
  | "AUDIT-SEVERITY-INCREASED";

export interface AuditPolicyViolation {
  readonly rule: AuditPolicyViolationRule;
  readonly target: string;
  readonly message: string;
}

export interface AuditEvaluationResult {
  readonly passed: boolean;
  readonly violations: readonly AuditPolicyViolation[];
  readonly summary: {
    readonly totalVulnerablePackages: number;
    readonly directAdvisoryPackages: number;
    readonly propagatedPackages: number;
    readonly matchedApprovedExceptions: readonly string[];
    readonly matchedProposedExceptions: readonly string[];
  };
}

interface ValidatedAdvisoryViaObject {
  readonly source: number | string;
  readonly name: string;
  readonly dependency?: string;
  readonly title: string;
  readonly url: string;
  readonly severity: AuditSeverity;
  readonly range: string;
}

interface ValidatedVulnerabilityEntry {
  readonly name: string;
  readonly severity: AuditSeverity;
  readonly isDirect: boolean;
  readonly via: readonly (string | ValidatedAdvisoryViaObject)[];
  readonly nodes: readonly string[];
}

export interface ParsedAuditReport {
  readonly auditReportVersion: 2;
  readonly vulnerabilities: Readonly<Record<string, ValidatedVulnerabilityEntry>>;
  readonly metadataCounts: Readonly<Record<AuditSeverity | "total", number>>;
}

interface LockfileDependencyGraph {
  readonly packages: Readonly<Record<string, LockfilePackageEntry>>;
  readonly nodesByPackageName: ReadonlyMap<string, ReadonlySet<string>>;
  readonly directRootDeps: ReadonlySet<string>;
  readonly prodReachableNodes: ReadonlySet<string>;
  readonly reverseConsumerEdges: ReadonlyMap<string, ReadonlySet<string>>;
}

const SEVERITY_KEYS = ["info", "low", "moderate", "high", "critical"] as const;

const SEVERITY_RANK: Readonly<Record<AuditSeverity, number>> = {
  info: 0,
  low: 1,
  moderate: 2,
  high: 3,
  critical: 4,
};

const VALID_PLANES = new Set<string>([
  "mobile-runtime",
  "build-prebuild",
  "dev-cli",
  "ci-lint",
]);

const GHSA_PATTERN = /^GHSA-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{4}$/;
const ISO_DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/;
const HTTP_URL_PATTERN = /^https?:\/\/\S+$/;
const MS_PER_DAY = 24 * 60 * 60 * 1000;

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isNonEmptyTrimmedString(value: unknown): value is string {
  return typeof value === "string" && value.trim().length > 0 && value.trim() === value;
}

function isNonEmptyText(value: unknown): value is string {
  return typeof value === "string" && value.trim().length > 0;
}

function isSeverity(value: unknown): value is AuditSeverity {
  return typeof value === "string" && Object.prototype.hasOwnProperty.call(SEVERITY_RANK, value);
}

function parseIsoDateUtc(dateStr: string): number | null {
  if (!ISO_DATE_PATTERN.test(dateStr)) {
    return null;
  }
  const [y, m, d] = dateStr.split("-").map(Number);
  const utc = Date.UTC(y, m - 1, d);
  const check = new Date(utc);
  if (
    check.getUTCFullYear() !== y ||
    check.getUTCMonth() !== m - 1 ||
    check.getUTCDate() !== d
  ) {
    return null;
  }
  return utc;
}

export function extractPackageNameFromNodePath(
  nodePath: string,
  explicitName?: string,
): string | null {
  if (nodePath === "") {
    return "";
  }
  if (!nodePath.startsWith("node_modules/")) {
    return null;
  }
  const marker = "node_modules/";
  const lastIdx = nodePath.lastIndexOf(marker);
  const suffix = nodePath.slice(lastIdx + marker.length);
  const parts = suffix.split("/");
  const validSuffix =
    (parts.length === 1 && parts[0].length > 0 && !parts[0].startsWith("@")) ||
    (parts.length === 2 &&
      parts[0].startsWith("@") &&
      parts[0].length > 1 &&
      parts[1].length > 0);
  if (!validSuffix) {
    return null;
  }
  if (isNonEmptyTrimmedString(explicitName)) {
    return explicitName;
  }
  return suffix;
}

export function extractGhsaId(url: unknown): string | null {
  if (typeof url !== "string") {
    return null;
  }
  const match = /\/(GHSA-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{4})(?:$|[/?#])/.exec(url);
  return match ? match[1] : null;
}

function formatEdge(from: string, to: string): string {
  return `${from === "" ? "<root>" : from} -> ${to}`;
}

function edgeKey(from: string, to: string): string {
  return `${from}=>${to}`;
}

function validateAllowedEdgesTopology(
  allowedNodePaths: readonly string[],
  allowedPropagatedPackages: Readonly<Record<string, AllowedPropagatedPackage>>,
  allowedEdges: readonly ReviewedDependencyEdge[],
  rootIsDirect: boolean,
  recordTarget: string,
): AuditPolicyViolation[] {
  const violations: AuditPolicyViolation[] = [];
  const forward = new Map<string, Set<string>>();
  const reverse = new Map<string, Set<string>>();
  const seenEdges = new Set<string>();

  for (const edge of allowedEdges) {
    const key = edgeKey(edge.from, edge.to);
    if (seenEdges.has(key)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: `Duplicate edge "${formatEdge(edge.from, edge.to)}" in enforcedExposure.allowedDependencyEdges.`,
      });
      continue;
    }
    seenEdges.add(key);

    if (!forward.has(edge.from)) {
      forward.set(edge.from, new Set());
    }
    forward.get(edge.from)!.add(edge.to);

    if (!reverse.has(edge.to)) {
      reverse.set(edge.to, new Set());
    }
    reverse.get(edge.to)!.add(edge.from);
  }

  const reachableFromRoot = new Set<string>([""]);
  const fwdQueue: string[] = [""];
  while (fwdQueue.length > 0) {
    const cur = fwdQueue.shift()!;
    for (const next of forward.get(cur) ?? []) {
      if (!reachableFromRoot.has(next)) {
        reachableFromRoot.add(next);
        fwdQueue.push(next);
      }
    }
  }

  const reachesTarget = new Set<string>(allowedNodePaths);
  const revQueue: string[] = [...allowedNodePaths];
  while (revQueue.length > 0) {
    const cur = revQueue.shift()!;
    for (const prev of reverse.get(cur) ?? []) {
      if (!reachesTarget.has(prev)) {
        reachesTarget.add(prev);
        revQueue.push(prev);
      }
    }
  }

  for (const rootNode of allowedNodePaths) {
    if (!reachableFromRoot.has(rootNode)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: `Exempted node "${rootNode}" is not reachable from workspace root "" in enforcedExposure.allowedDependencyEdges.`,
      });
    }
  }

  const hasDirectRootEdge = allowedNodePaths.some((n) => seenEdges.has(edgeKey("", n)));
  if (hasDirectRootEdge !== rootIsDirect) {
    violations.push({
      rule: "AUDIT-POLICY-INVALID",
      target: recordTarget,
      message: `enforcedExposure.isDirect (${String(rootIsDirect)}) disagrees with root edges in allowedDependencyEdges.`,
    });
  }

  for (const edge of allowedEdges) {
    if (!reachableFromRoot.has(edge.from) || !reachesTarget.has(edge.to)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: `Edge "${formatEdge(edge.from, edge.to)}" does not lie on a chain from workspace root "" to allowedNodePaths.`,
      });
    }
  }

  for (const [wrapperName, wrapperSpec] of Object.entries(allowedPropagatedPackages)) {
    const wrapperDirectEdge = wrapperSpec.nodePaths.some((n) => seenEdges.has(edgeKey("", n)));
    if (wrapperDirectEdge !== wrapperSpec.isDirect) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: `allowedPropagatedPackages["${wrapperName}"].isDirect (${String(wrapperSpec.isDirect)}) disagrees with root edges in allowedDependencyEdges.`,
      });
    }
    for (const wNode of wrapperSpec.nodePaths) {
      if (!reachableFromRoot.has(wNode) || !reachesTarget.has(wNode)) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message: `Propagated node "${wNode}" ("${wrapperName}") is not connected between workspace root "" and allowedNodePaths.`,
        });
      }
    }
  }

  return violations;
}

export function validateExceptionPolicy(
  rawPolicy: unknown,
  referenceDateIso: string,
): { policy: AuditExceptionPolicy | null; violations: AuditPolicyViolation[] } {
  const violations: AuditPolicyViolation[] = [];
  const refUtc = parseIsoDateUtc(referenceDateIso);
  if (refUtc === null) {
    violations.push({
      rule: "AUDIT-POLICY-INVALID",
      target: "referenceDate",
      message: `Invalid reference date "${referenceDateIso}" (expected valid YYYY-MM-DD).`,
    });
    return { policy: null, violations };
  }

  if (!isRecord(rawPolicy) || rawPolicy.version !== 1 || !Array.isArray(rawPolicy.exceptions)) {
    violations.push({
      rule: "AUDIT-POLICY-INVALID",
      target: "npm-audit-exceptions.json",
      message: "Exception policy must be a JSON object with version: 1 and an exceptions array.",
    });
    return { policy: null, violations };
  }

  const maxWindowDays = rawPolicy.maxExceptionWindowDays;
  if (
    typeof maxWindowDays !== "number" ||
    !Number.isInteger(maxWindowDays) ||
    maxWindowDays < 1 ||
    maxWindowDays > 30
  ) {
    violations.push({
      rule: "AUDIT-POLICY-INVALID",
      target: "maxExceptionWindowDays",
      message: "maxExceptionWindowDays must be an integer between 1 and 30.",
    });
    return { policy: null, violations };
  }

  const seenKeys = new Set<string>();
  const validatedRecords: AuditExceptionRecord[] = [];

  for (let index = 0; index < rawPolicy.exceptions.length; index += 1) {
    const item = rawPolicy.exceptions[index];
    const label = `exceptions[${index}]`;
    if (!isRecord(item)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: label,
        message: "Exception entry must be an object.",
      });
      continue;
    }

    const ghsaId = typeof item.ghsaId === "string" ? item.ghsaId : "";
    const packageName = isNonEmptyTrimmedString(item.packageName) ? item.packageName : "";
    const installedVersion = isNonEmptyTrimmedString(item.installedVersion)
      ? item.installedVersion
      : "";
    const recordTarget =
      ghsaId && packageName ? `${packageName}@${installedVersion || "?"} (${ghsaId})` : label;

    if (!GHSA_PATTERN.test(ghsaId)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: `Invalid GHSA identifier "${ghsaId}".`,
      });
    }
    if (!packageName || !installedVersion) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "packageName and installedVersion must be non-empty trimmed strings.",
      });
    }

    const compositeKey = `${ghsaId}|${packageName}`;
    if (seenKeys.has(compositeKey)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: `Duplicate exception record for ${packageName} (${ghsaId}).`,
      });
    }
    seenKeys.add(compositeKey);

    if (!isSeverity(item.severity) || item.severity === "info") {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "severity must be one of low, moderate, high, or critical.",
      });
    }

    if (
      !Array.isArray(item.dependencyChains) ||
      item.dependencyChains.length === 0 ||
      item.dependencyChains.some((c) => !isNonEmptyText(c))
    ) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "dependencyChains must be a non-empty array of strings.",
      });
    }

    // Validate automatically enforced exposure properties.
    if (!isRecord(item.enforcedExposure)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message:
          "enforcedExposure is required and must separate machine-enforced lockfile/audit exposure from manualVerificationEvidence.",
      });
    } else {
      const enf = item.enforcedExposure;
      let enfStructureOk = true;

      if (typeof enf.isDirect !== "boolean" || typeof enf.inProductionDependencies !== "boolean") {
        enfStructureOk = false;
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message: "enforcedExposure requires boolean isDirect and inProductionDependencies.",
        });
      }

      if (
        !Array.isArray(enf.allowedNodePaths) ||
        enf.allowedNodePaths.length === 0 ||
        new Set(enf.allowedNodePaths).size !== enf.allowedNodePaths.length ||
        enf.allowedNodePaths.some(
          (p) =>
            typeof p !== "string" ||
            extractPackageNameFromNodePath(p) === null ||
            (packageName.length > 0 && extractPackageNameFromNodePath(p) !== packageName),
        )
      ) {
        enfStructureOk = false;
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message:
            "enforcedExposure.allowedNodePaths must be a non-empty unique array of node_modules/... paths matching packageName.",
        });
      }

      if (!isRecord(enf.allowedPropagatedPackages)) {
        enfStructureOk = false;
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message: "enforcedExposure.allowedPropagatedPackages must be an object.",
        });
      } else {
        for (const [wPkg, wVal] of Object.entries(enf.allowedPropagatedPackages)) {
          if (
            !isNonEmptyTrimmedString(wPkg) ||
            !isRecord(wVal) ||
            !isNonEmptyTrimmedString(wVal.version) ||
            typeof wVal.isDirect !== "boolean" ||
            typeof wVal.inProductionDependencies !== "boolean" ||
            !Array.isArray(wVal.nodePaths) ||
            wVal.nodePaths.length === 0 ||
            new Set(wVal.nodePaths).size !== wVal.nodePaths.length ||
            wVal.nodePaths.some(
              (np) =>
                typeof np !== "string" || extractPackageNameFromNodePath(np) !== wPkg,
            )
          ) {
            enfStructureOk = false;
            violations.push({
              rule: "AUDIT-POLICY-INVALID",
              target: recordTarget,
              message: `enforcedExposure.allowedPropagatedPackages["${wPkg}"] requires exact version, boolean isDirect and inProductionDependencies, and matching node_modules/... nodePaths.`,
            });
          }
        }
      }

      if (
        !Array.isArray(enf.allowedDependencyEdges) ||
        enf.allowedDependencyEdges.length === 0 ||
        enf.allowedDependencyEdges.some(
          (e) =>
            !isRecord(e) ||
            typeof e.from !== "string" ||
            typeof e.to !== "string" ||
            e.from === e.to ||
            (e.from !== "" && extractPackageNameFromNodePath(e.from) === null) ||
            extractPackageNameFromNodePath(e.to) === null,
        )
      ) {
        enfStructureOk = false;
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message:
            "enforcedExposure.allowedDependencyEdges must be a non-empty array of { from, to } lockfile node-path edges.",
        });
      }

      if (enfStructureOk) {
        violations.push(
          ...validateAllowedEdgesTopology(
            enf.allowedNodePaths as string[],
            enf.allowedPropagatedPackages as Record<string, AllowedPropagatedPackage>,
            enf.allowedDependencyEdges as ReviewedDependencyEdge[],
            enf.isDirect as boolean,
            recordTarget,
          ),
        );
      }
    }

    const reviewedUtc =
      typeof item.reviewedOn === "string" ? parseIsoDateUtc(item.reviewedOn) : null;
    const expiresUtc =
      typeof item.expiresOn === "string" ? parseIsoDateUtc(item.expiresOn) : null;

    // Validate manually verified evidence.
    if (!isRecord(item.manualVerificationEvidence)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "manualVerificationEvidence must be an object.",
      });
    } else {
      const man = item.manualVerificationEvidence;
      const evidenceUtc =
        typeof man.evidenceDate === "string" ? parseIsoDateUtc(man.evidenceDate) : null;
      if (
        typeof man.bundledInProductionApp !== "boolean" ||
        typeof man.runtimeReachable !== "boolean" ||
        !Array.isArray(man.executionPlanes) ||
        man.executionPlanes.length === 0 ||
        man.executionPlanes.some((p) => typeof p !== "string" || !VALID_PLANES.has(p)) ||
        evidenceUtc === null ||
        !isNonEmptyText(man.verificationMethod) ||
        !isNonEmptyText(man.verificationSummary) ||
        !Array.isArray(man.reassessmentTriggers) ||
        man.reassessmentTriggers.length === 0 ||
        man.reassessmentTriggers.some((t) => !isNonEmptyText(t))
      ) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message:
            "manualVerificationEvidence requires boolean bundledInProductionApp and runtimeReachable, valid executionPlanes, YYYY-MM-DD evidenceDate, verificationMethod, verificationSummary, and non-empty reassessmentTriggers.",
        });
      } else {
        if (evidenceUtc > refUtc) {
          violations.push({
            rule: "AUDIT-POLICY-INVALID",
            target: recordTarget,
            message: `manualVerificationEvidence.evidenceDate (${String(man.evidenceDate)}) cannot be in the future relative to current date (${referenceDateIso}).`,
          });
        }
        if (reviewedUtc !== null && evidenceUtc > reviewedUtc) {
          violations.push({
            rule: "AUDIT-POLICY-INVALID",
            target: recordTarget,
            message: `manualVerificationEvidence.evidenceDate (${String(man.evidenceDate)}) cannot be later than reviewedOn (${String(item.reviewedOn)}).`,
          });
        }
      }
    }

    if (!isNonEmptyText(item.remediationUnavailableReason)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "remediationUnavailableReason must be a non-empty string.",
      });
    }

    if (
      !Array.isArray(item.compensatingControls) ||
      item.compensatingControls.length === 0 ||
      item.compensatingControls.some((c) => !isNonEmptyText(c))
    ) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "compensatingControls must be a non-empty array of strings.",
      });
    }

    if (!isNonEmptyText(item.removalCondition)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "removalCondition must be a non-empty string.",
      });
    }

    // Validate review/expiration dates and chronology (DEP-005).
    if (reviewedUtc === null || expiresUtc === null) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "reviewedOn and expiresOn must be valid YYYY-MM-DD dates.",
      });
    } else {
      if (reviewedUtc > refUtc) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message: `reviewedOn (${String(item.reviewedOn)}) cannot be in the future relative to current date (${referenceDateIso}).`,
        });
      }

      const windowDays = Math.round((expiresUtc - reviewedUtc) / MS_PER_DAY);
      if (windowDays < 1 || windowDays > maxWindowDays) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message: `Exception window (${windowDays} days) must be between 1 and ${maxWindowDays} days from reviewedOn (${String(item.reviewedOn)} -> ${String(item.expiresOn)}).`,
        });
      }

      if (refUtc > expiresUtc) {
        violations.push({
          rule: "AUDIT-EXCEPTION-EXPIRED",
          target: recordTarget,
          message: `Security exception expired on ${String(item.expiresOn)} (current reference date: ${referenceDateIso}); automatic renewal is prohibited.`,
        });
      }
    }

    // Validate approval state and approval chronology (DEP-005).
    if (!isRecord(item.approval)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: recordTarget,
        message: "approval must be an object.",
      });
    } else {
      const app = item.approval;
      if (
        (app.status !== "proposed" && app.status !== "approved") ||
        typeof app.approved !== "boolean" ||
        !isNonEmptyText(app.decisionReference)
      ) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: recordTarget,
          message:
            "approval requires status ('proposed'|'approved'), boolean approved, and non-empty decisionReference.",
        });
      } else if (app.status === "proposed" && !app.approved) {
        if (app.approvedBy !== null || app.approvedOn !== null) {
          violations.push({
            rule: "AUDIT-POLICY-INVALID",
            target: recordTarget,
            message:
              "Proposed exceptions must have approved=false, approvedBy=null, and approvedOn=null.",
          });
        }
      } else {
        const approvedUtc =
          typeof app.approvedOn === "string" ? parseIsoDateUtc(app.approvedOn) : null;
        if (
          app.approved !== true ||
          app.status !== "approved" ||
          !isNonEmptyText(app.approvedBy) ||
          approvedUtc === null
        ) {
          violations.push({
            rule: "AUDIT-POLICY-INVALID",
            target: recordTarget,
            message:
              "Approved exceptions require status='approved', approved=true, non-empty approvedBy, and valid YYYY-MM-DD approvedOn.",
          });
        } else {
          if (approvedUtc > refUtc) {
            violations.push({
              rule: "AUDIT-POLICY-INVALID",
              target: recordTarget,
              message: `approvedOn (${String(app.approvedOn)}) cannot be in the future relative to current date (${referenceDateIso}).`,
            });
          }
          if (reviewedUtc !== null && approvedUtc < reviewedUtc) {
            violations.push({
              rule: "AUDIT-POLICY-INVALID",
              target: recordTarget,
              message: `approvedOn (${String(app.approvedOn)}) cannot precede reviewedOn (${String(item.reviewedOn)}).`,
            });
          }
          if (expiresUtc !== null && approvedUtc > expiresUtc) {
            violations.push({
              rule: "AUDIT-POLICY-INVALID",
              target: recordTarget,
              message: `approvedOn (${String(app.approvedOn)}) cannot be after expiresOn (${String(item.expiresOn)}).`,
            });
          }
        }
      }
    }

    validatedRecords.push(item as unknown as AuditExceptionRecord);
  }

  const hasStructuralErrors = violations.some((v) => v.rule === "AUDIT-POLICY-INVALID");
  return {
    policy: hasStructuralErrors
      ? null
      : {
          version: 1,
          maxExceptionWindowDays: maxWindowDays,
          exceptions: validatedRecords,
        },
    violations,
  };
}

function buildLockfileGraph(
  rawLockfile: unknown,
): { graph: LockfileDependencyGraph | null; violations: AuditPolicyViolation[] } {
  const violations: AuditPolicyViolation[] = [];
  if (!isRecord(rawLockfile) || !isRecord(rawLockfile.packages)) {
    violations.push({
      rule: "AUDIT-POLICY-INVALID",
      target: "package-lock.json",
      message: "package-lock.json is missing a valid packages map.",
    });
    return { graph: null, violations };
  }

  const rawPackages = rawLockfile.packages;
  if (!isRecord(rawPackages[""])) {
    violations.push({
      rule: "AUDIT-POLICY-INVALID",
      target: "package-lock.json",
      message: 'package-lock.json packages map must contain workspace root entry "".',
    });
    return { graph: null, violations };
  }

  const packages: Record<string, LockfilePackageEntry> = {};
  const nodesByPackageName = new Map<string, Set<string>>();

  for (const [nodePath, rawEntry] of Object.entries(rawPackages)) {
    if (!isRecord(rawEntry)) {
      violations.push({
        rule: "AUDIT-POLICY-INVALID",
        target: `package-lock.json:${nodePath || "<root>"}`,
        message: "Lockfile package entry must be an object.",
      });
      return { graph: null, violations };
    }

    for (const depField of [
      "dependencies",
      "devDependencies",
      "optionalDependencies",
      "peerDependencies",
    ] as const) {
      const mapVal = rawEntry[depField];
      if (
        mapVal !== undefined &&
        (!isRecord(mapVal) || Object.values(mapVal).some((v) => typeof v !== "string"))
      ) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: `package-lock.json:${nodePath || "<root>"}.${depField}`,
          message: `Lockfile ${depField} must map dependency names to version spec strings.`,
        });
        return { graph: null, violations };
      }
    }

    if (nodePath !== "") {
      const pkgName = extractPackageNameFromNodePath(
        nodePath,
        typeof rawEntry.name === "string" ? rawEntry.name : undefined,
      );
      if (!pkgName) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: `package-lock.json:${nodePath}`,
          message: `Unrecognized lockfile node path "${nodePath}".`,
        });
        return { graph: null, violations };
      }
      if (rawEntry.link !== true && !isNonEmptyTrimmedString(rawEntry.version)) {
        violations.push({
          rule: "AUDIT-POLICY-INVALID",
          target: `package-lock.json:${nodePath}`,
          message: `Installed lockfile package "${nodePath}" is missing a valid version string.`,
        });
        return { graph: null, violations };
      }
      if (!nodesByPackageName.has(pkgName)) {
        nodesByPackageName.set(pkgName, new Set());
      }
      nodesByPackageName.get(pkgName)!.add(nodePath);
    }

    packages[nodePath] = rawEntry as unknown as LockfilePackageEntry;
  }

  function resolveInstalledTarget(fromNodePath: string, depName: string): string | null {
    let cur = fromNodePath;
    while (true) {
      const candidate =
        cur === "" ? `node_modules/${depName}` : `${cur}/node_modules/${depName}`;
      if (Object.prototype.hasOwnProperty.call(packages, candidate)) {
        return candidate;
      }
      if (cur === "") {
        return null;
      }
      const parentIdx = cur.lastIndexOf("/node_modules/");
      if (parentIdx !== -1) {
        cur = cur.slice(0, parentIdx);
      } else if (cur.startsWith("node_modules/")) {
        cur = "";
      } else {
        return null;
      }
    }
  }

  const rootEntry = packages[""];
  const directRootDeps = new Set<string>();
  const forwardProdEdges = new Map<string, Set<string>>();
  const reverseConsumerEdges = new Map<string, Set<string>>();

  function recordReverseEdge(fromPath: string, toPath: string): void {
    if (fromPath === toPath) {
      return;
    }
    if (!reverseConsumerEdges.has(toPath)) {
      reverseConsumerEdges.set(toPath, new Set());
    }
    reverseConsumerEdges.get(toPath)!.add(fromPath);
  }

  function recordForwardProdEdge(fromPath: string, toPath: string): void {
    if (fromPath === toPath) {
      return;
    }
    if (!forwardProdEdges.has(fromPath)) {
      forwardProdEdges.set(fromPath, new Set());
    }
    forwardProdEdges.get(fromPath)!.add(toPath);
  }

  // Root workspace package "" edges.
  for (const [depField, isProdField] of [
    ["dependencies", true],
    ["optionalDependencies", true],
    ["peerDependencies", true],
    ["devDependencies", false],
  ] as const) {
    const depMap = rootEntry[depField];
    if (!depMap) {
      continue;
    }
    for (const depName of Object.keys(depMap)) {
      const resolved = resolveInstalledTarget("", depName);
      if (!resolved) {
        continue;
      }
      directRootDeps.add(resolved);
      recordReverseEdge("", resolved);
      if (isProdField) {
        recordForwardProdEdge("", resolved);
      }
    }
  }

  // Installed node_modules package edges.
  for (const [fromPath, entry] of Object.entries(packages)) {
    if (fromPath === "") {
      continue;
    }
    for (const depField of ["dependencies", "optionalDependencies", "devDependencies"] as const) {
      const depMap = entry[depField];
      if (!depMap) {
        continue;
      }
      for (const depName of Object.keys(depMap)) {
        const resolved = resolveInstalledTarget(fromPath, depName);
        if (!resolved) {
          continue;
        }
        recordReverseEdge(fromPath, resolved);
        if (depField !== "devDependencies") {
          recordForwardProdEdge(fromPath, resolved);
        }
      }
    }

    if (entry.peerDependencies) {
      for (const depName of Object.keys(entry.peerDependencies)) {
        const resolved = resolveInstalledTarget(fromPath, depName);
        if (!resolved) {
          continue;
        }
        // Record peer consumers on non-direct transitive packages so peer-only consumers of an exempted
        // transitive dependency cannot escape detection.
        if (!directRootDeps.has(resolved)) {
          recordReverseEdge(fromPath, resolved);
        }
      }
    }
  }

  // Compute production-reachable lockfile nodes from "".
  const prodReachableNodes = new Set<string>();
  const prodQueue: string[] = [...(forwardProdEdges.get("") ?? [])];
  for (const initial of prodQueue) {
    const entry = packages[initial];
    if (entry && entry.dev !== true && entry.devOptional !== true) {
      prodReachableNodes.add(initial);
    }
  }
  const cursorQueue = [...prodReachableNodes];
  while (cursorQueue.length > 0) {
    const cur = cursorQueue.shift()!;
    for (const next of forwardProdEdges.get(cur) ?? []) {
      if (prodReachableNodes.has(next)) {
        continue;
      }
      const nextEntry = packages[next];
      if (nextEntry && nextEntry.dev !== true && nextEntry.devOptional !== true) {
        prodReachableNodes.add(next);
        cursorQueue.push(next);
      }
    }
  }

  return {
    graph: {
      packages,
      nodesByPackageName,
      directRootDeps,
      prodReachableNodes,
      reverseConsumerEdges,
    },
    violations,
  };
}

function validateExceptionAgainstLockfileGraph(
  exc: AuditExceptionRecord,
  graph: LockfileDependencyGraph,
): AuditPolicyViolation[] {
  const violations: AuditPolicyViolation[] = [];
  const targetLabel = `${exc.packageName} (${exc.ghsaId})`;
  const enf = exc.enforcedExposure;

  const installedNodesForPkg = graph.nodesByPackageName.get(exc.packageName) ?? new Set<string>();
  const allowedNodeSet = new Set<string>(enf.allowedNodePaths);

  for (const actualNode of installedNodesForPkg) {
    if (!allowedNodeSet.has(actualNode)) {
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: targetLabel,
        message: `Lockfile contains unreviewed installation path "${actualNode}" for "${exc.packageName}"; manual exposure evidence requires reassessment.`,
      });
    }
  }

  for (const expectedNode of enf.allowedNodePaths) {
    const lockEntry = graph.packages[expectedNode];
    if (!lockEntry) {
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: targetLabel,
        message: `Reviewed installation path "${expectedNode}" is missing from package-lock.json; dependency exposure requires reassessment.`,
      });
      continue;
    }
    if (lockEntry.version !== exc.installedVersion) {
      violations.push({
        rule: "AUDIT-UNREVIEWED-VERSION",
        target: targetLabel,
        message: `Lockfile version at "${expectedNode}" is "${lockEntry.version ?? "missing"}", expected reviewed version "${exc.installedVersion}".`,
      });
    }
  }

  const actualIsDirect = enf.allowedNodePaths.some((np) => graph.directRootDeps.has(np));
  if (actualIsDirect !== enf.isDirect) {
    violations.push({
      rule: "AUDIT-UNEXPECTED-EXPOSURE",
      target: targetLabel,
      message: `Direct dependency status for "${exc.packageName}" changed in package-lock.json from reviewed isDirect=${String(enf.isDirect)} to ${String(actualIsDirect)}; reassessment required.`,
    });
  }

  const actualInProd = enf.allowedNodePaths.some((np) => graph.prodReachableNodes.has(np));
  if (actualInProd !== enf.inProductionDependencies) {
    violations.push({
      rule: "AUDIT-UNEXPECTED-EXPOSURE",
      target: targetLabel,
      message: `Production dependency exposure for "${exc.packageName}" changed in package-lock.json from reviewed inProductionDependencies=${String(enf.inProductionDependencies)} to ${String(actualInProd)}; reassessment required.`,
    });
  }

  // Traverse actual reverse consumer closure in package-lock.json starting from all installed nodes of packageName.
  const seedNodes = new Set<string>([...enf.allowedNodePaths, ...installedNodesForPkg]);
  const visitedNodes = new Set<string>();
  const revQueue: string[] = [];
  for (const seed of seedNodes) {
    if (graph.packages[seed]) {
      visitedNodes.add(seed);
      revQueue.push(seed);
    }
  }

  const actualEdges = new Map<string, ReviewedDependencyEdge>();
  while (revQueue.length > 0) {
    const toNode = revQueue.shift()!;
    for (const fromNode of graph.reverseConsumerEdges.get(toNode) ?? []) {
      actualEdges.set(edgeKey(fromNode, toNode), { from: fromNode, to: toNode });
      if (fromNode !== "" && !visitedNodes.has(fromNode)) {
        visitedNodes.add(fromNode);
        revQueue.push(fromNode);
      }
    }
  }

  // Verify every reviewed node reaches workspace root "" in the actual lockfile graph.
  const forwardActual = new Map<string, Set<string>>();
  for (const edge of actualEdges.values()) {
    if (!forwardActual.has(edge.from)) {
      forwardActual.set(edge.from, new Set());
    }
    forwardActual.get(edge.from)!.add(edge.to);
  }
  const reachableActual = new Set<string>([""]);
  const fwdQueue: string[] = [""];
  while (fwdQueue.length > 0) {
    const cur = fwdQueue.shift()!;
    for (const next of forwardActual.get(cur) ?? []) {
      if (!reachableActual.has(next)) {
        reachableActual.add(next);
        fwdQueue.push(next);
      }
    }
  }
  for (const expectedNode of enf.allowedNodePaths) {
    if (graph.packages[expectedNode] && !reachableActual.has(expectedNode)) {
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: targetLabel,
        message: `Exempted node "${expectedNode}" is not reachable from workspace root "" in package-lock.json.`,
      });
    }
  }

  const allowedEdgeMap = new Map<string, ReviewedDependencyEdge>();
  for (const edge of enf.allowedDependencyEdges) {
    allowedEdgeMap.set(edgeKey(edge.from, edge.to), edge);
  }

  for (const [key, edge] of actualEdges.entries()) {
    if (!allowedEdgeMap.has(key)) {
      const detail =
        edge.from === "" && allowedNodeSet.has(edge.to)
          ? `Transitive-to-direct dependency change detected (${formatEdge(edge.from, edge.to)})`
          : `Unreviewed consumer or dependency chain edge detected in package-lock.json (${formatEdge(edge.from, edge.to)})`;
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: targetLabel,
        message: `${detail}; manual exposure evidence requires reassessment.`,
      });
    }
  }

  for (const [key, edge] of allowedEdgeMap.entries()) {
    if (!actualEdges.has(key)) {
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: targetLabel,
        message: `Reviewed dependency edge (${formatEdge(edge.from, edge.to)}) is no longer present in package-lock.json; reassessment required.`,
      });
    }
  }

  // Validate all propagated wrapper specs against lockfile nodes, versions, directness, and prod exposure.
  for (const [wrapperName, wrapperSpec] of Object.entries(enf.allowedPropagatedPackages)) {
    const installedWrapperNodes = graph.nodesByPackageName.get(wrapperName) ?? new Set<string>();
    const allowedWrapperNodeSet = new Set<string>(wrapperSpec.nodePaths);

    for (const actualWNode of installedWrapperNodes) {
      if (visitedNodes.has(actualWNode) && !allowedWrapperNodeSet.has(actualWNode)) {
        violations.push({
          rule: "AUDIT-UNEXPECTED-EXPOSURE",
          target: `${wrapperName} (${exc.ghsaId})`,
          message: `Propagated package "${wrapperName}" is installed at unreviewed lockfile path "${actualWNode}".`,
        });
      }
    }

    for (const wNode of wrapperSpec.nodePaths) {
      const wEntry = graph.packages[wNode];
      if (!wEntry) {
        violations.push({
          rule: "AUDIT-UNEXPECTED-EXPOSURE",
          target: `${wrapperName} (${exc.ghsaId})`,
          message: `Reviewed propagated node path "${wNode}" for "${wrapperName}" is missing from package-lock.json.`,
        });
        continue;
      }
      if (wEntry.version !== wrapperSpec.version) {
        violations.push({
          rule: "AUDIT-UNREVIEWED-VERSION",
          target: `${wrapperName} (${exc.ghsaId})`,
          message: `Propagated package "${wrapperName}" at "${wNode}" has lockfile version "${wEntry.version ?? "missing"}", expected "${wrapperSpec.version}".`,
        });
      }
    }

    const wrapperActualDirect = wrapperSpec.nodePaths.some((np) => graph.directRootDeps.has(np));
    if (wrapperActualDirect !== wrapperSpec.isDirect) {
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: `${wrapperName} (${exc.ghsaId})`,
        message: `Propagated package "${wrapperName}" directness changed in package-lock.json from isDirect=${String(wrapperSpec.isDirect)} to ${String(wrapperActualDirect)}.`,
      });
    }

    const wrapperActualProd = wrapperSpec.nodePaths.some((np) => graph.prodReachableNodes.has(np));
    if (wrapperActualProd !== wrapperSpec.inProductionDependencies) {
      violations.push({
        rule: "AUDIT-UNEXPECTED-EXPOSURE",
        target: `${wrapperName} (${exc.ghsaId})`,
        message: `Propagated package "${wrapperName}" production exposure changed in package-lock.json from inProductionDependencies=${String(wrapperSpec.inProductionDependencies)} to ${String(wrapperActualProd)}.`,
      });
    }
  }

  return violations;
}

export function validatePolicyAgainstLockfile(options: {
  rawPolicy: unknown;
  rawLockfile: unknown;
  referenceDateIso?: string;
}): { passed: boolean; policy: AuditExceptionPolicy | null; violations: AuditPolicyViolation[] } {
  const referenceDateIso = options.referenceDateIso ?? new Date().toISOString().slice(0, 10);
  const violations: AuditPolicyViolation[] = [];

  const policyCheck = validateExceptionPolicy(options.rawPolicy, referenceDateIso);
  violations.push(...policyCheck.violations);

  const lockCheck = buildLockfileGraph(options.rawLockfile);
  violations.push(...lockCheck.violations);

  if (policyCheck.policy && lockCheck.graph) {
    for (const exc of policyCheck.policy.exceptions) {
      violations.push(...validateExceptionAgainstLockfileGraph(exc, lockCheck.graph));
    }
  }

  return {
    passed: violations.length === 0,
    policy: policyCheck.policy,
    violations,
  };
}

export function parseNpmAuditJson(
  rawStdout: string,
  label = "npm audit --json",
): { report: ParsedAuditReport | null; violations: AuditPolicyViolation[] } {
  const violations: AuditPolicyViolation[] = [];
  if (typeof rawStdout !== "string" || rawStdout.trim().length === 0) {
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} produced empty output.`,
    });
    return { report: null, violations };
  }

  let parsed: unknown;
  try {
    parsed = JSON.parse(rawStdout);
  } catch (error) {
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} output is not valid JSON: ${error instanceof Error ? error.message : String(error)}`,
    });
    return { report: null, violations };
  }

  if (!isRecord(parsed)) {
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} root payload must be a JSON object.`,
    });
    return { report: null, violations };
  }

  if ("error" in parsed && parsed.error !== undefined && parsed.error !== null) {
    const errSummary = isRecord(parsed.error)
      ? `${String(parsed.error.code ?? "ERROR")}: ${String(parsed.error.summary ?? "")}`
      : String(parsed.error);
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} returned an npm error object instead of an audit report (${errSummary}).`,
    });
    return { report: null, violations };
  }

  if (
    parsed.auditReportVersion !== 2 ||
    !isRecord(parsed.vulnerabilities) ||
    !isRecord(parsed.metadata)
  ) {
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} must be an auditReportVersion 2 object containing vulnerabilities and metadata.`,
    });
    return { report: null, violations };
  }

  const metaVulns = parsed.metadata.vulnerabilities;
  if (!isRecord(metaVulns)) {
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} metadata.vulnerabilities is missing or invalid.`,
    });
    return { report: null, violations };
  }

  const metadataCounts: Record<AuditSeverity | "total", number> = {
    info: 0,
    low: 0,
    moderate: 0,
    high: 0,
    critical: 0,
    total: 0,
  };
  for (const key of [...SEVERITY_KEYS, "total"] as const) {
    const val = metaVulns[key];
    if (typeof val !== "number" || !Number.isInteger(val) || val < 0) {
      violations.push({
        rule: "AUDIT-MALFORMED-OUTPUT",
        target: label,
        message: `${label} metadata.vulnerabilities.${key} must be a non-negative integer.`,
      });
      return { report: null, violations };
    }
    metadataCounts[key] = val;
  }

  const computedCounts: Record<AuditSeverity | "total", number> = {
    info: 0,
    low: 0,
    moderate: 0,
    high: 0,
    critical: 0,
    total: 0,
  };

  const rawVulnsMap = parsed.vulnerabilities;
  const vulnerabilities: Record<string, ValidatedVulnerabilityEntry> = {};

  for (const [pkgKey, rawEntry] of Object.entries(rawVulnsMap)) {
    const entryTarget = `${label}:${pkgKey}`;
    if (
      !isRecord(rawEntry) ||
      !isNonEmptyTrimmedString(rawEntry.name) ||
      rawEntry.name !== pkgKey ||
      !isSeverity(rawEntry.severity) ||
      typeof rawEntry.isDirect !== "boolean" ||
      !Array.isArray(rawEntry.via) ||
      rawEntry.via.length === 0 ||
      !Array.isArray(rawEntry.nodes) ||
      rawEntry.nodes.length === 0 ||
      rawEntry.nodes.some(
        (n) => typeof n !== "string" || extractPackageNameFromNodePath(n, pkgKey) === null,
      )
    ) {
      violations.push({
        rule: "AUDIT-MALFORMED-OUTPUT",
        target: entryTarget,
        message: `Vulnerability entry "${pkgKey}" has malformed schema fields.`,
      });
      return { report: null, violations };
    }

    if (
      rawEntry.effects !== undefined &&
      (!Array.isArray(rawEntry.effects) ||
        rawEntry.effects.some((ef) => !isNonEmptyTrimmedString(ef)))
    ) {
      violations.push({
        rule: "AUDIT-MALFORMED-OUTPUT",
        target: entryTarget,
        message: `Vulnerability entry "${pkgKey}" has malformed effects array.`,
      });
      return { report: null, violations };
    }

    if (rawEntry.range !== undefined && !isNonEmptyText(rawEntry.range)) {
      violations.push({
        rule: "AUDIT-MALFORMED-OUTPUT",
        target: entryTarget,
        message: `Vulnerability entry "${pkgKey}" has malformed range field.`,
      });
      return { report: null, violations };
    }

    const validatedVia: (string | ValidatedAdvisoryViaObject)[] = [];
    for (let viaIdx = 0; viaIdx < rawEntry.via.length; viaIdx += 1) {
      const viaItem = rawEntry.via[viaIdx];
      const viaTarget = `${entryTarget}.via[${viaIdx}]`;

      if (typeof viaItem === "string") {
        if (!isNonEmptyTrimmedString(viaItem)) {
          violations.push({
            rule: "AUDIT-MALFORMED-OUTPUT",
            target: viaTarget,
            message: `Invalid empty or whitespace string member in "${pkgKey}.via".`,
          });
          return { report: null, violations };
        }
        if (viaItem === pkgKey) {
          violations.push({
            rule: "AUDIT-MALFORMED-OUTPUT",
            target: viaTarget,
            message: `Self-referential via dependency "${viaItem}" in "${pkgKey}.via".`,
          });
          return { report: null, violations };
        }
        if (!Object.prototype.hasOwnProperty.call(rawVulnsMap, viaItem)) {
          violations.push({
            rule: "AUDIT-MALFORMED-OUTPUT",
            target: viaTarget,
            message: `Via member "${viaItem}" in "${pkgKey}.via" references a package missing from vulnerabilities.`,
          });
          return { report: null, violations };
        }
        validatedVia.push(viaItem);
      } else if (isRecord(viaItem)) {
        const validSource =
          (typeof viaItem.source === "number" &&
            Number.isInteger(viaItem.source) &&
            viaItem.source >= 0) ||
          isNonEmptyTrimmedString(viaItem.source);
        const validDep =
          viaItem.dependency === undefined ||
          (isNonEmptyTrimmedString(viaItem.dependency) && viaItem.dependency === pkgKey);

        if (
          !validSource ||
          !isNonEmptyTrimmedString(viaItem.name) ||
          viaItem.name !== pkgKey ||
          !validDep ||
          !isNonEmptyText(viaItem.title) ||
          typeof viaItem.url !== "string" ||
          !HTTP_URL_PATTERN.test(viaItem.url) ||
          !isSeverity(viaItem.severity) ||
          !isNonEmptyText(viaItem.range)
        ) {
          violations.push({
            rule: "AUDIT-MALFORMED-OUTPUT",
            target: viaTarget,
            message: `Malformed advisory object in "${pkgKey}.via[${viaIdx}]".`,
          });
          return { report: null, violations };
        }

        if (SEVERITY_RANK[rawEntry.severity] < SEVERITY_RANK[viaItem.severity]) {
          violations.push({
            rule: "AUDIT-MALFORMED-OUTPUT",
            target: viaTarget,
            message: `Package "${pkgKey}" severity "${rawEntry.severity}" is lower than its own advisory severity "${viaItem.severity}".`,
          });
          return { report: null, violations };
        }

        validatedVia.push({
          source: viaItem.source as number | string,
          name: viaItem.name,
          ...(typeof viaItem.dependency === "string" ? { dependency: viaItem.dependency } : {}),
          title: viaItem.title,
          url: viaItem.url,
          severity: viaItem.severity,
          range: viaItem.range,
        });
      } else {
        violations.push({
          rule: "AUDIT-MALFORMED-OUTPUT",
          target: viaTarget,
          message: `Invalid via member of type "${viaItem === null ? "null" : Array.isArray(viaItem) ? "array" : typeof viaItem}" in "${pkgKey}.via[${viaIdx}]".`,
        });
        return { report: null, violations };
      }
    }

    computedCounts[rawEntry.severity] += 1;
    computedCounts.total += 1;

    vulnerabilities[pkgKey] = {
      name: rawEntry.name,
      severity: rawEntry.severity,
      isDirect: rawEntry.isDirect,
      via: validatedVia,
      nodes: rawEntry.nodes as string[],
    };
  }

  const sumBySeverity =
    metadataCounts.info +
    metadataCounts.low +
    metadataCounts.moderate +
    metadataCounts.high +
    metadataCounts.critical;
  if (sumBySeverity !== metadataCounts.total) {
    violations.push({
      rule: "AUDIT-MALFORMED-OUTPUT",
      target: label,
      message: `${label} metadata severity sum (${sumBySeverity}) does not equal metadata total (${metadataCounts.total}).`,
    });
    return { report: null, violations };
  }

  for (const key of [...SEVERITY_KEYS, "total"] as const) {
    if (metadataCounts[key] !== computedCounts[key]) {
      violations.push({
        rule: "AUDIT-MALFORMED-OUTPUT",
        target: label,
        message: `${label} metadata.vulnerabilities.${key} (${metadataCounts[key]}) does not match vulnerability entries (${computedCounts[key]}).`,
      });
      return { report: null, violations };
    }
  }

  return {
    report: {
      auditReportVersion: 2,
      vulnerabilities,
      metadataCounts,
    },
    violations,
  };
}

function validateCrossReportConsistency(
  fullReport: ParsedAuditReport,
  prodReport: ParsedAuditReport,
  graph: LockfileDependencyGraph,
): AuditPolicyViolation[] {
  const violations: AuditPolicyViolation[] = [];

  for (const [pkgName, prodEntry] of Object.entries(prodReport.vulnerabilities)) {
    const fullEntry = fullReport.vulnerabilities[pkgName];
    if (!fullEntry) {
      violations.push({
        rule: "AUDIT-REPORT-INCONSISTENT",
        target: `npm audit --omit=dev --json:${pkgName}`,
        message: `Production audit reported vulnerable package "${pkgName}" that is absent from the full audit report.`,
      });
      continue;
    }

    if (SEVERITY_RANK[prodEntry.severity] > SEVERITY_RANK[fullEntry.severity]) {
      violations.push({
        rule: "AUDIT-REPORT-INCONSISTENT",
        target: `npm audit --omit=dev --json:${pkgName}`,
        message: `Production audit reported higher severity ("${prodEntry.severity}") for "${pkgName}" than the full audit report ("${fullEntry.severity}").`,
      });
    }

    if (prodEntry.isDirect !== fullEntry.isDirect) {
      violations.push({
        rule: "AUDIT-REPORT-INCONSISTENT",
        target: `npm audit --omit=dev --json:${pkgName}`,
        message: `Production audit reported isDirect=${String(prodEntry.isDirect)} for "${pkgName}", disagreeing with full audit isDirect=${String(fullEntry.isDirect)}.`,
      });
    }

    const fullNodes = new Set(fullEntry.nodes);
    for (const nodePath of prodEntry.nodes) {
      if (!fullNodes.has(nodePath)) {
        violations.push({
          rule: "AUDIT-REPORT-INCONSISTENT",
          target: `npm audit --omit=dev --json:${pkgName}`,
          message: `Production audit reported node "${nodePath}" for "${pkgName}" that is absent from the full audit report.`,
        });
      }
      const lockEntry = graph.packages[nodePath];
      if (lockEntry && (lockEntry.dev === true || lockEntry.devOptional === true)) {
        violations.push({
          rule: "AUDIT-REPORT-INCONSISTENT",
          target: `npm audit --omit=dev --json:${pkgName}`,
          message: `Production audit reported dev-only lockfile node "${nodePath}" for "${pkgName}".`,
        });
      }
    }

    const fullAdvisoryUrls = new Set(
      fullEntry.via.filter((v): v is ValidatedAdvisoryViaObject => isRecord(v)).map((v) => v.url),
    );
    const fullViaChildren = new Set(
      fullEntry.via.filter((v): v is string => typeof v === "string"),
    );
    for (const prodVia of prodEntry.via) {
      if (isRecord(prodVia) && !fullAdvisoryUrls.has(prodVia.url)) {
        violations.push({
          rule: "AUDIT-REPORT-INCONSISTENT",
          target: `npm audit --omit=dev --json:${pkgName}`,
          message: `Production audit reported advisory "${prodVia.url}" on "${pkgName}" that is absent from the full audit report.`,
        });
      } else if (typeof prodVia === "string" && !fullViaChildren.has(prodVia)) {
        violations.push({
          rule: "AUDIT-REPORT-INCONSISTENT",
          target: `npm audit --omit=dev --json:${pkgName}`,
          message: `Production audit reported via dependency "${prodVia}" on "${pkgName}" that is absent from the full audit report.`,
        });
      }
    }
  }

  for (const [pkgName, fullEntry] of Object.entries(fullReport.vulnerabilities)) {
    const hasStrictProdNode = fullEntry.nodes.some((np) => {
      const lockEntry = graph.packages[np];
      return (
        graph.prodReachableNodes.has(np) &&
        lockEntry !== undefined &&
        lockEntry.optional !== true &&
        lockEntry.dev !== true &&
        lockEntry.devOptional !== true
      );
    });
    if (!hasStrictProdNode) {
      continue;
    }

    const hasDirectAdvisories = fullEntry.via.some((v) => isRecord(v));
    const hasProdChildInVia = fullEntry.via.some(
      (v) => typeof v === "string" && Boolean(prodReport.vulnerabilities[v]),
    );

    if ((hasDirectAdvisories || hasProdChildInVia) && !prodReport.vulnerabilities[pkgName]) {
      violations.push({
        rule: "AUDIT-REPORT-INCONSISTENT",
        target: `npm audit --omit=dev --json:${pkgName}`,
        message: `Production audit omitted production package "${pkgName}" present in the full audit report.`,
      });
    }
  }

  return violations;
}

function evaluateSingleAuditReport(options: {
  report: ParsedAuditReport;
  otherReport: ParsedAuditReport;
  scope: "full" | "prod";
  exceptionsByKey: ReadonlyMap<string, AuditExceptionRecord>;
  graph: LockfileDependencyGraph;
  matchedApproved: Set<string>;
  matchedProposed: Set<string>;
  observedDirectAdvisoryKeys: Set<string>;
  lockfileCheckedExceptions: Set<string>;
}): AuditPolicyViolation[] {
  const {
    report,
    otherReport,
    scope,
    exceptionsByKey,
    graph,
    matchedApproved,
    matchedProposed,
    observedDirectAdvisoryKeys,
    lockfileCheckedExceptions,
  } = options;

  const violations: AuditPolicyViolation[] = [];
  const vulns = report.vulnerabilities;
  const prodReport = scope === "prod" ? report : otherReport;

  const rootCoveringExceptions = new Map<string, AuditExceptionRecord[]>();
  const rootValid = new Map<string, boolean>();

  // Pass 1: Evaluate all packages carrying direct advisory objects in `via`.
  for (const entry of Object.values(vulns)) {
    const advisoryObjects = entry.via.filter((item): item is ValidatedAdvisoryViaObject =>
      isRecord(item),
    );
    if (advisoryObjects.length === 0) {
      continue;
    }

    const coveringForPackage: AuditExceptionRecord[] = [];
    let allAdvisoriesValidForPkg = true;

    const inProdGraph =
      scope === "prod" ||
      Boolean(prodReport.vulnerabilities[entry.name]) ||
      entry.nodes.some((np) => graph.prodReachableNodes.has(np));

    for (const adv of advisoryObjects) {
      const ghsaId = extractGhsaId(adv.url);
      if (!ghsaId) {
        allAdvisoriesValidForPkg = false;
        violations.push({
          rule: "AUDIT-UNEXEMPTED-ADVISORY",
          target: entry.name,
          message: `Package "${entry.name}" carries an advisory without a recognized GHSA URL (${adv.url}).`,
        });
        continue;
      }

      const compositeKey = `${ghsaId}|${entry.name}`;
      observedDirectAdvisoryKeys.add(compositeKey);

      const exc = exceptionsByKey.get(compositeKey);
      if (!exc) {
        allAdvisoriesValidForPkg = false;
        violations.push({
          rule: "AUDIT-UNEXEMPTED-ADVISORY",
          target: `${entry.name} (${ghsaId})`,
          message: `Unexempted advisory ${ghsaId} on package "${entry.name}" (${adv.title}).`,
        });
        continue;
      }

      coveringForPackage.push(exc);

      if (!lockfileCheckedExceptions.has(compositeKey)) {
        lockfileCheckedExceptions.add(compositeKey);
        const lockViolations = validateExceptionAgainstLockfileGraph(exc, graph);
        if (lockViolations.length > 0) {
          allAdvisoriesValidForPkg = false;
          violations.push(...lockViolations);
        }
      }

      if (!exc.approval.approved || exc.approval.status !== "approved") {
        allAdvisoriesValidForPkg = false;
        matchedProposed.add(`${exc.ghsaId} (${exc.packageName}@${exc.installedVersion})`);
        violations.push({
          rule: "AUDIT-EXCEPTION-UNAPPROVED",
          target: `${entry.name} (${ghsaId})`,
          message: `Proposed exception for ${ghsaId} on ${entry.name}@${exc.installedVersion} is pending explicit maintainer approval (status="${exc.approval.status}", approved=${String(exc.approval.approved)}).`,
        });
      } else {
        matchedApproved.add(`${exc.ghsaId} (${exc.packageName}@${exc.installedVersion})`);
      }

      if (SEVERITY_RANK[adv.severity] > SEVERITY_RANK[exc.severity]) {
        allAdvisoriesValidForPkg = false;
        violations.push({
          rule: "AUDIT-SEVERITY-INCREASED",
          target: `${entry.name} (${ghsaId})`,
          message: `Advisory ${ghsaId} severity increased from reviewed "${exc.severity}" to "${adv.severity}".`,
        });
      }

      if (entry.isDirect !== exc.enforcedExposure.isDirect) {
        allAdvisoriesValidForPkg = false;
        violations.push({
          rule: "AUDIT-UNEXPECTED-EXPOSURE",
          target: `${entry.name} (${ghsaId})`,
          message: `Audit report isDirect=${String(entry.isDirect)} for "${entry.name}" disagrees with reviewed isDirect=${String(exc.enforcedExposure.isDirect)}.`,
        });
      }

      for (const nodePath of entry.nodes) {
        if (!exc.enforcedExposure.allowedNodePaths.includes(nodePath)) {
          allAdvisoriesValidForPkg = false;
          violations.push({
            rule: "AUDIT-UNEXPECTED-EXPOSURE",
            target: `${entry.name} (${ghsaId})`,
            message: `Package "${entry.name}" appeared at unreviewed dependency path "${nodePath}".`,
          });
        }
        const lockEntry = graph.packages[nodePath];
        const actualVersion = lockEntry?.version;
        if (!actualVersion || actualVersion !== exc.installedVersion) {
          allAdvisoriesValidForPkg = false;
          violations.push({
            rule: "AUDIT-UNREVIEWED-VERSION",
            target: `${entry.name} (${ghsaId})`,
            message: `Installed version at "${nodePath}" is "${actualVersion ?? "missing"}", expected reviewed version "${exc.installedVersion}".`,
          });
        }
      }

      if (inProdGraph !== exc.enforcedExposure.inProductionDependencies) {
        allAdvisoriesValidForPkg = false;
        violations.push({
          rule: "AUDIT-UNEXPECTED-EXPOSURE",
          target: `${entry.name} (${ghsaId})`,
          message: `Advisory ${ghsaId} on "${entry.name}" production dependency exposure is ${String(inProdGraph)}, expected reviewed ${String(exc.enforcedExposure.inProductionDependencies)}; reassessment required.`,
        });
      }
    }

    if (coveringForPackage.length > 0) {
      const maxAllowedRank = Math.max(
        ...coveringForPackage.map((c) => SEVERITY_RANK[c.severity]),
      );
      if (SEVERITY_RANK[entry.severity] > maxAllowedRank) {
        allAdvisoriesValidForPkg = false;
        violations.push({
          rule: "AUDIT-SEVERITY-INCREASED",
          target: entry.name,
          message: `Package "${entry.name}" aggregate severity "${entry.severity}" exceeds maximum reviewed exception severity.`,
        });
      }
    }

    rootCoveringExceptions.set(entry.name, coveringForPackage);
    rootValid.set(
      entry.name,
      allAdvisoriesValidForPkg && coveringForPackage.length === advisoryObjects.length,
    );
  }

  // Helper to resolve root exceptions for any package in `vulns` (cycle-safe).
  const resolvedExceptionsMemo = new Map<
    string,
    { validRoots: boolean; roots: AuditExceptionRecord[] }
  >();
  function resolveRootsForPackage(
    pkgName: string,
    visiting: Set<string>,
  ): { validRoots: boolean; roots: AuditExceptionRecord[] } {
    const cached = resolvedExceptionsMemo.get(pkgName);
    if (cached) {
      return cached;
    }
    if (visiting.has(pkgName)) {
      return { validRoots: false, roots: [] };
    }
    const entry = vulns[pkgName];
    if (!entry) {
      return { validRoots: false, roots: [] };
    }

    visiting.add(pkgName);
    const childPkgNames = entry.via.filter((item): item is string => typeof item === "string");
    const ownRoots = rootCoveringExceptions.get(pkgName) ?? [];
    let valid = rootCoveringExceptions.has(pkgName) ? (rootValid.get(pkgName) ?? false) : true;
    const collected: AuditExceptionRecord[] = [...ownRoots];

    if (childPkgNames.length === 0 && !rootCoveringExceptions.has(pkgName)) {
      valid = false;
    }

    for (const childName of childPkgNames) {
      const childRes = resolveRootsForPackage(childName, visiting);
      if (!childRes.validRoots || childRes.roots.length === 0) {
        valid = false;
      }
      for (const r of childRes.roots) {
        if (!collected.includes(r)) {
          collected.push(r);
        }
      }
    }

    visiting.delete(pkgName);
    const outcome = { validRoots: valid && collected.length > 0, roots: collected };
    resolvedExceptionsMemo.set(pkgName, outcome);
    return outcome;
  }

  // Pass 2: Verify every propagated/wrapper entry (`via` contains child package names).
  for (const entry of Object.values(vulns)) {
    const childPkgNames = entry.via.filter((item): item is string => typeof item === "string");
    if (childPkgNames.length === 0) {
      continue;
    }

    const { roots } = resolveRootsForPackage(entry.name, new Set());
    if (roots.length === 0) {
      violations.push({
        rule: "AUDIT-UNEXEMPTED-ADVISORY",
        target: entry.name,
        message: `Propagated vulnerability on "${entry.name}" (via ${childPkgNames.join(", ")}) does not trace to any reviewed advisory exception.`,
      });
      continue;
    }

    const rootsByPkg = new Map<string, AuditExceptionRecord[]>();
    for (const r of roots) {
      const list = rootsByPkg.get(r.packageName) ?? [];
      list.push(r);
      rootsByPkg.set(r.packageName, list);
    }

    const inProdGraph =
      scope === "prod" ||
      Boolean(prodReport.vulnerabilities[entry.name]) ||
      entry.nodes.some((np) => graph.prodReachableNodes.has(np));

    for (const [rootPkg, group] of rootsByPkg.entries()) {
      const authorizing = group.filter((exc) =>
        Object.prototype.hasOwnProperty.call(
          exc.enforcedExposure.allowedPropagatedPackages,
          entry.name,
        ),
      );
      if (authorizing.length === 0) {
        violations.push({
          rule: "AUDIT-UNEXPECTED-EXPOSURE",
          target: entry.name,
          message: `Package "${entry.name}" now inherits vulnerability from "${rootPkg}" (${group.map((g) => g.ghsaId).join(", ")}), which is not in allowedPropagatedPackages.`,
        });
        continue;
      }

      for (const exc of authorizing) {
        const wrapperSpec = exc.enforcedExposure.allowedPropagatedPackages[entry.name];
        const allowedEdgesSet = new Set(
          exc.enforcedExposure.allowedDependencyEdges.map((e) => edgeKey(e.from, e.to)),
        );

        if (entry.isDirect !== wrapperSpec.isDirect) {
          violations.push({
            rule: "AUDIT-UNEXPECTED-EXPOSURE",
            target: `${entry.name} (${exc.ghsaId})`,
            message: `Propagated package "${entry.name}" isDirect=${String(entry.isDirect)} disagrees with reviewed isDirect=${String(wrapperSpec.isDirect)}.`,
          });
        }

        if (inProdGraph !== wrapperSpec.inProductionDependencies) {
          violations.push({
            rule: "AUDIT-UNEXPECTED-EXPOSURE",
            target: `${entry.name} (${exc.ghsaId})`,
            message: `Propagated package "${entry.name}" production dependency exposure is ${String(inProdGraph)}, expected reviewed ${String(wrapperSpec.inProductionDependencies)}.`,
          });
        }

        for (const nodePath of entry.nodes) {
          if (!wrapperSpec.nodePaths.includes(nodePath)) {
            violations.push({
              rule: "AUDIT-UNEXPECTED-EXPOSURE",
              target: `${entry.name} (${exc.ghsaId})`,
              message: `Propagated package "${entry.name}" appeared at unreviewed installation path "${nodePath}".`,
            });
          }
          const lockEntry = graph.packages[nodePath];
          const actualVer = lockEntry?.version;
          if (!actualVer || actualVer !== wrapperSpec.version) {
            violations.push({
              rule: "AUDIT-UNREVIEWED-VERSION",
              target: `${entry.name} (${exc.ghsaId})`,
              message: `Propagated package "${entry.name}" at "${nodePath}" is version "${actualVer ?? "missing"}", expected reviewed version "${wrapperSpec.version}".`,
            });
          }
        }

        // Verify each via child tracing to `exc` corresponds to a reviewed dependency edge in allowedDependencyEdges.
        for (const childName of childPkgNames) {
          const childTrace = resolveRootsForPackage(childName, new Set());
          if (!childTrace.roots.includes(exc)) {
            continue;
          }
          const childEntry = vulns[childName];
          if (!childEntry) {
            continue;
          }
          const hasReviewedViaEdge = entry.nodes.some((parentNode) =>
            childEntry.nodes.some((childNode) =>
              allowedEdgesSet.has(edgeKey(parentNode, childNode)),
            ),
          );
          if (!hasReviewedViaEdge) {
            violations.push({
              rule: "AUDIT-UNEXPECTED-EXPOSURE",
              target: `${entry.name} (${exc.ghsaId})`,
              message: `Audit via chain "${entry.name} -> ${childName}" is not an authorized edge in enforcedExposure.allowedDependencyEdges.`,
            });
          }
        }
      }
    }

    const maxRootRank = Math.max(...roots.map((r) => SEVERITY_RANK[r.severity]));
    if (SEVERITY_RANK[entry.severity] > maxRootRank) {
      violations.push({
        rule: "AUDIT-SEVERITY-INCREASED",
        target: entry.name,
        message: `Propagated package "${entry.name}" severity "${entry.severity}" exceeds maximum reviewed root exception severity.`,
      });
    }
  }

  return violations;
}

function deduplicateViolations(
  violations: readonly AuditPolicyViolation[],
): AuditPolicyViolation[] {
  const seen = new Set<string>();
  const unique: AuditPolicyViolation[] = [];
  for (const v of violations) {
    const key = `${v.rule}|${v.target}|${v.message}`;
    if (!seen.has(key)) {
      seen.add(key);
      unique.push(v);
    }
  }
  return unique;
}

export function evaluateNpmAuditExecution(options: {
  fullAudit: NpmAuditCommandExecution;
  prodAudit: NpmAuditCommandExecution;
  rawPolicy: unknown;
  rawLockfile: unknown;
  referenceDateIso?: string;
}): AuditEvaluationResult {
  const referenceDateIso = options.referenceDateIso ?? new Date().toISOString().slice(0, 10);
  const violations: AuditPolicyViolation[] = [];

  for (const [label, exec] of [
    ["npm audit --json", options.fullAudit] as const,
    ["npm audit --omit=dev --json", options.prodAudit] as const,
  ]) {
    if (!isRecord(exec)) {
      violations.push({
        rule: "AUDIT-EXEC-FAILURE",
        target: label,
        message: `Missing execution result for ${label}.`,
      });
    } else if (exec.errorMessage) {
      violations.push({
        rule: "AUDIT-EXEC-FAILURE",
        target: label,
        message: `Failed to execute ${label}: ${exec.errorMessage}`,
      });
    } else if (exec.signal) {
      violations.push({
        rule: "AUDIT-EXEC-FAILURE",
        target: label,
        message: `${label} terminated by signal ${exec.signal}.`,
      });
    } else if (exec.status !== 0 && exec.status !== 1) {
      violations.push({
        rule: "AUDIT-EXEC-FAILURE",
        target: label,
        message: `${label} failed with unexpected exit code ${String(exec.status)}${exec.stderr ? `: ${exec.stderr.trim().slice(0, 240)}` : ""}.`,
      });
    }
  }

  const lockCheck = buildLockfileGraph(options.rawLockfile);
  violations.push(...lockCheck.violations);

  const policyCheck = validateExceptionPolicy(options.rawPolicy, referenceDateIso);
  violations.push(...policyCheck.violations);

  if (violations.some((v) => v.rule === "AUDIT-EXEC-FAILURE")) {
    return {
      passed: false,
      violations: deduplicateViolations(violations),
      summary: {
        totalVulnerablePackages: 0,
        directAdvisoryPackages: 0,
        propagatedPackages: 0,
        matchedApprovedExceptions: [],
        matchedProposedExceptions: [],
      },
    };
  }

  const fullParsed = parseNpmAuditJson(options.fullAudit.stdout, "npm audit --json");
  violations.push(...fullParsed.violations);

  const prodParsed = parseNpmAuditJson(
    options.prodAudit.stdout,
    "npm audit --omit=dev --json",
  );
  violations.push(...prodParsed.violations);

  for (const [label, exec, report] of [
    ["npm audit --json", options.fullAudit, fullParsed.report] as const,
    ["npm audit --omit=dev --json", options.prodAudit, prodParsed.report] as const,
  ]) {
    if (!report) {
      continue;
    }
    if (exec.status === 1 && report.metadataCounts.total === 0) {
      violations.push({
        rule: "AUDIT-EXEC-FAILURE",
        target: label,
        message: `${label} exited with code 1 despite reporting 0 total vulnerabilities.`,
      });
    } else if (exec.status === 0 && report.metadataCounts.total > 0) {
      violations.push({
        rule: "AUDIT-EXEC-FAILURE",
        target: label,
        message: `${label} exited with code 0 despite reporting ${report.metadataCounts.total} vulnerabilities.`,
      });
    }
  }

  if (!fullParsed.report || !prodParsed.report || !policyCheck.policy || !lockCheck.graph) {
    return {
      passed: false,
      violations: deduplicateViolations(violations),
      summary: {
        totalVulnerablePackages: 0,
        directAdvisoryPackages: 0,
        propagatedPackages: 0,
        matchedApprovedExceptions: [],
        matchedProposedExceptions: [],
      },
    };
  }

  violations.push(
    ...validateCrossReportConsistency(
      fullParsed.report,
      prodParsed.report,
      lockCheck.graph,
    ),
  );

  const exceptionsByKey = new Map<string, AuditExceptionRecord>();
  for (const exc of policyCheck.policy.exceptions) {
    exceptionsByKey.set(`${exc.ghsaId}|${exc.packageName}`, exc);
  }

  const matchedApproved = new Set<string>();
  const matchedProposed = new Set<string>();
  const observedDirectAdvisoryKeys = new Set<string>();
  const lockfileCheckedExceptions = new Set<string>();

  violations.push(
    ...evaluateSingleAuditReport({
      report: fullParsed.report,
      otherReport: prodParsed.report,
      scope: "full",
      exceptionsByKey,
      graph: lockCheck.graph,
      matchedApproved,
      matchedProposed,
      observedDirectAdvisoryKeys,
      lockfileCheckedExceptions,
    }),
  );

  violations.push(
    ...evaluateSingleAuditReport({
      report: prodParsed.report,
      otherReport: fullParsed.report,
      scope: "prod",
      exceptionsByKey,
      graph: lockCheck.graph,
      matchedApproved,
      matchedProposed,
      observedDirectAdvisoryKeys,
      lockfileCheckedExceptions,
    }),
  );

  // DEP-006: Reject obsolete exceptions that no longer correspond to an advisory in either report.
  for (const exc of policyCheck.policy.exceptions) {
    const compositeKey = `${exc.ghsaId}|${exc.packageName}`;
    if (!observedDirectAdvisoryKeys.has(compositeKey)) {
      const stateDesc = exc.approval.approved ? "Active approved exception" : "Exception record";
      violations.push({
        rule: "AUDIT-EXCEPTION-OBSOLETE",
        target: `${exc.packageName}@${exc.installedVersion} (${exc.ghsaId})`,
        message: `${stateDesc} for ${exc.ghsaId} on "${exc.packageName}" no longer corresponds to any advisory in either the full or production audit report; remove resolved exception records.`,
      });
    }
  }

  const allPackageNames = new Set<string>([
    ...Object.keys(fullParsed.report.vulnerabilities),
    ...Object.keys(prodParsed.report.vulnerabilities),
  ]);
  let directAdvisoryPackages = 0;
  let propagatedPackages = 0;
  for (const pkgName of allPackageNames) {
    const fullEntry = fullParsed.report.vulnerabilities[pkgName];
    const prodEntry = prodParsed.report.vulnerabilities[pkgName];
    const hasDirectAdvisory = [fullEntry, prodEntry].some(
      (entry) => entry !== undefined && entry.via.some((v) => isRecord(v)),
    );
    if (hasDirectAdvisory) {
      directAdvisoryPackages += 1;
    } else {
      propagatedPackages += 1;
    }
  }

  const uniqueViolations = deduplicateViolations(violations);
  return {
    passed: uniqueViolations.length === 0,
    violations: uniqueViolations,
    summary: {
      totalVulnerablePackages: allPackageNames.size,
      directAdvisoryPackages,
      propagatedPackages,
      matchedApprovedExceptions: [...matchedApproved].sort(),
      matchedProposedExceptions: [...matchedProposed].sort(),
    },
  };
}
