import { toPosix } from "./paths.mts";
import type { ArchitecturePolicy } from "./policy.mts";

export type OwnerKind =
  | "app"
  | "bootstrap"
  | "features"
  | "core"
  | "shared"
  | "design-system"
  | "localization"
  | "external"
  | "unknown";

export type OwnerInfo = {
  id: string;
  kind: OwnerKind;
  feature?: string;
  coreModule?: string;
};

export function classifyOwnerId(ownerId: string): OwnerInfo {
  if (ownerId === "app") return { id: ownerId, kind: "app" };
  if (ownerId === "bootstrap") return { id: ownerId, kind: "bootstrap" };
  if (ownerId === "shared") return { id: ownerId, kind: "shared" };
  if (ownerId === "design-system") return { id: ownerId, kind: "design-system" };
  if (ownerId === "localization") return { id: ownerId, kind: "localization" };
  if (ownerId.startsWith("features/")) {
    const feature = ownerId.slice("features/".length);
    return { id: ownerId, kind: "features", feature };
  }
  if (ownerId.startsWith("core/")) {
    const coreModule = ownerId.slice("core/".length);
    return { id: ownerId, kind: "core", coreModule };
  }
  return { id: ownerId, kind: "unknown" };
}

export function ownerFromTargetPath(filePath: string, policy: ArchitecturePolicy): OwnerInfo | null {
  const normalized = toPosix(filePath);
  if (!normalized.startsWith(`${policy.sourceRoot}/`)) {
    return { id: "external", kind: "external" };
  }
  const relative = normalized.slice(policy.sourceRoot.length + 1);
  const [root, second] = relative.split("/");
  if (root === "app") return classifyOwnerId("app");
  if (root === "bootstrap") return classifyOwnerId("bootstrap");
  if (root === "shared") return classifyOwnerId("shared");
  if (root === "design-system") return classifyOwnerId("design-system");
  if (root === "localization") return classifyOwnerId("localization");
  if (root === "features" && second && policy.features.includes(second)) {
    return classifyOwnerId(`features/${second}`);
  }
  if (root === "core" && second && policy.coreModules.includes(second)) {
    return classifyOwnerId(`core/${second}`);
  }
  return null;
}

export function resolveOwner(
  filePath: string,
  policy: ArchitecturePolicy,
  ownerMap: Record<string, string>,
): OwnerInfo {
  const normalized = toPosix(filePath);
  const fromTarget = ownerFromTargetPath(normalized, policy);
  if (fromTarget && fromTarget.kind !== "unknown") {
    return fromTarget;
  }
  const mapped = ownerMap[normalized];
  if (mapped) {
    return classifyOwnerId(mapped);
  }
  if (!normalized.startsWith(`${policy.sourceRoot}/`)) {
    return { id: "external", kind: "external" };
  }
  return { id: "unknown", kind: "unknown" };
}

export function layerKey(owner: OwnerInfo): string {
  return owner.kind === "features" || owner.kind === "core" ? owner.kind : owner.id;
}

export function isPublicEntry(filePath: string, owner: OwnerInfo, policy: ArchitecturePolicy): boolean {
  const entries = policy.publicEntryPoints[owner.id] ?? [];
  return entries.includes(toPosix(filePath));
}
