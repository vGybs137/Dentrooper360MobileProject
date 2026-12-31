import { assertOperatorClinicDbName } from "../assertOperatorClinicDbName";

import { createClinicSqliteIncarnation } from "./createClinicSqliteIncarnation";
import type { ClinicSqliteEncryptionVersion } from "./clinicSqliteEncryption.types";
import { readClinicSqliteEncryptionBinding } from "./readClinicSqliteEncryptionBinding";
import { writeClinicSqliteEncryptionBinding } from "./writeClinicSqliteEncryptionBinding";

/**
 * Records encryption-version metadata for one operator database.
 * Legacy v1 provenance is persisted only after a successful open.
 */
export async function persistClinicSqliteEncryptionBinding(
  customerId: string,
  operatorId: string,
  dbName: string,
  version: ClinicSqliteEncryptionVersion,
  incarnation?: string,
): Promise<string> {
  const verifiedName = assertOperatorClinicDbName(
    customerId,
    operatorId,
    dbName,
  );
  const existing = await readClinicSqliteEncryptionBinding(
    customerId,
    operatorId,
  );
  if (
    existing &&
    existing.dbName === verifiedName &&
    existing.version === version
  ) {
    return existing.incarnation;
  }

  const nextIncarnation = incarnation ?? createClinicSqliteIncarnation();
  await writeClinicSqliteEncryptionBinding(customerId, operatorId, {
    version,
    dbName: verifiedName,
    incarnation: nextIncarnation,
  });
  return nextIncarnation;
}
