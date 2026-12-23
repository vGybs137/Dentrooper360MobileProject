import type { DeviceCredentialSnapshot } from "./deviceCredentialSnapshot.types";

export function collectRefreshTokens(
  snapshot: DeviceCredentialSnapshot,
): string[] {
  const tokens = new Set<string>();
  const add = (value: string | null | undefined) => {
    const trimmed = value?.trim();
    if (trimmed) {
      tokens.add(trimmed);
    }
  };

  add(snapshot.activeToken);
  add(snapshot.storedActiveToken);
  for (const customerId of snapshot.customerIds) {
    add(snapshot.clinicTokens[customerId]);
  }

  return [...tokens];
}
