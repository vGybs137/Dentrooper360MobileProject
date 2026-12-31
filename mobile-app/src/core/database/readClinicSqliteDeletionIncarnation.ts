import { readClinicSqliteEncryptionBinding } from "./sqlcipher/readClinicSqliteEncryptionBinding";

const UNBOUND_INCARNATION = "unbound";

/** Incarnation recorded on a deletion obligation for this operator store. */
export async function readClinicSqliteDeletionIncarnation(
  customerId: string,
  operatorId: string,
): Promise<string> {
  const binding = await readClinicSqliteEncryptionBinding(
    customerId,
    operatorId,
  );
  return binding?.incarnation ?? UNBOUND_INCARNATION;
}
