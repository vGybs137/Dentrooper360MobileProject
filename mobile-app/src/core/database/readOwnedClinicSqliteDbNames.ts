import { loadClinicRegistry } from "./registry/loadClinicRegistry";

/** Filenames currently owned by the clinic registry. */
export async function readOwnedClinicSqliteDbNames(): Promise<Set<string>> {
  const registry = await loadClinicRegistry();
  return new Set(
    Object.values(registry.clinics)
      .map((entry) => entry.dbName)
      .filter((dbName) => Boolean(dbName)),
  );
}
