import { ApiError } from "@/core/api";
import {
  getOrCreateClinicRegistryEntry,
  isLegacyClinicDbName,
  readAccessTokenCustomerId,
  readActiveOperatorScope,
} from "@/core/database";
import { readRequestCredentials, useAuthStore } from "@/core/security";
import { canonicalCustomerId, canonicalOperatorId, sameCustomerId } from "@/shared";

export type SynchronizeOptions = {
  /**
   * When true, allow syncing a clinic other than auth.customerId.
   * Reserved for future warm-clinic background sync with a clinic-scoped token.
   * Default false — foreground sync must match the active session.
   */
  allowBackgroundClinic?: boolean;
};

/**
 * Ensures sync target, auth session, JWT claim, operator identity, and registry
 * row all agree. Throws before any network I/O on mismatch.
 */
export async function assertClinicSyncBinding(
  customerId: string,
  options: SynchronizeOptions = {},
): Promise<void> {
  const normalized = canonicalCustomerId(customerId);
  if (!normalized) {
    throw new ApiError("customerId is required for sync.", 400);
  }

  const store = useAuthStore.getState();
  const sessionCustomerId = canonicalCustomerId(store.customerId);
  if (!sessionCustomerId) {
    throw new ApiError("No active clinic session.", 401);
  }

  const operatorId = canonicalOperatorId(store.user?.operatorId);
  if (!operatorId) {
    throw new ApiError("A signed-in operator is required before sync.", 401);
  }

  if (!options.allowBackgroundClinic && normalized !== sessionCustomerId) {
    throw new ApiError(
      "Refusing to sync a clinic that is not the active session.",
      403,
    );
  }

  if (
    store.customerId &&
    sameCustomerId(store.customerId, normalized) &&
    store.customerId !== normalized
  ) {
    store.setCustomerId(normalized);
  }

  const accessToken = useAuthStore.getState().accessToken;
  if (!accessToken) {
    throw new ApiError("Authentication is required before sync.", 401);
  }
  if (!readRequestCredentials().providerSessionToken) {
    throw new ApiError("A signed-in provider is required before sync.", 401);
  }

  const jwtCustomerId = readAccessTokenCustomerId(accessToken);
  if (!jwtCustomerId) {
    throw new ApiError("Session token is missing a clinic claim.", 401);
  }

  if (!options.allowBackgroundClinic && jwtCustomerId !== normalized) {
    throw new ApiError(
      "Session token clinic does not match the sync target.",
      403,
    );
  }

  const scope = readActiveOperatorScope();
  if (!scope || scope.customerId !== normalized || scope.operatorId !== operatorId) {
    throw new ApiError("Operator session identity mismatch.", 403);
  }

  const entry = await getOrCreateClinicRegistryEntry(normalized, operatorId);
  if (
    entry.customerId !== normalized ||
    entry.operatorId !== operatorId ||
    isLegacyClinicDbName(entry.dbName)
  ) {
    throw new ApiError("Clinic registry identity mismatch.", 500);
  }
}
