import { cancelPendingClinicSqliteDeletes } from "../cancelPendingClinicSqliteDeletes";
import { cancelPendingClinicSqliteKeyDeletes } from "../cancelPendingClinicSqliteKeyDeletes";
import type { ActiveOperatorScope } from "../readActiveOperatorScope";

import { assertClinicSqliteKeyScope } from "./assertClinicSqliteKeyScope";
import { classifyUnboundClinicSqliteKey } from "./classifyUnboundClinicSqliteKey";
import type { ClinicSqliteArtifactInspection } from "./clinicSqliteArtifacts.types";
import type { ClinicSqliteEncryptionBinding } from "./clinicSqliteEncryption.types";
import { isPlaintextSqliteHeader } from "./sqliteHeader";

type ExistingKeyResolvers = {
  resolveV2: (dbName: string, scope: ActiveOperatorScope) => Promise<string>;
  resolveV1: (dbName: string, scope: ActiveOperatorScope) => Promise<string>;
};

/** Opens an existing operator database using persisted or classified key provenance. */
export async function resolveExistingClinicSqliteKey(
  dbName: string,
  scope: ActiveOperatorScope,
  inspection: ClinicSqliteArtifactInspection,
  binding: ClinicSqliteEncryptionBinding | null,
  resolvers: ExistingKeyResolvers,
): Promise<string> {
  if (inspection.header && isPlaintextSqliteHeader(inspection.header)) {
    throw new Error(
      "Refusing to open a plaintext clinic database. Encryption is required.",
    );
  }

  await cancelPendingClinicSqliteKeyDeletes(
    scope.customerId,
    scope.operatorId,
    dbName,
  );
  assertClinicSqliteKeyScope(scope);
  await cancelPendingClinicSqliteDeletes(
    scope.customerId,
    scope.operatorId,
    dbName,
  );
  assertClinicSqliteKeyScope(scope);

  if (binding?.version === "v2") {
    return resolvers.resolveV2(dbName, scope);
  }
  if (binding?.version === "v1") {
    return resolvers.resolveV1(dbName, scope);
  }

  const unbound = await classifyUnboundClinicSqliteKey(scope);
  if (unbound.kind === "v2") {
    return resolvers.resolveV2(dbName, scope);
  }
  if (unbound.kind === "v1") {
    return resolvers.resolveV1(dbName, scope);
  }
  if (unbound.kind === "missing-v2") {
    throw new Error(
      "Encrypted clinic database key is missing. The file was left in place.",
    );
  }

  throw new Error(
    "Encrypted clinic database encryption provenance is unknown. The file was left in place.",
  );
}
