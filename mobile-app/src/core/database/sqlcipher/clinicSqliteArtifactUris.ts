import {
  MIGRATING_SUFFIX,
  PLAINTEXT_SUFFIX,
  SIDECAR_SUFFIXES,
} from "./sqliteMigration.constants";

/** Main database URI plus WAL, SHM, journal and migration leftovers. */
export function clinicSqliteArtifactUris(databaseUri: string): string[] {
  const uris = [databaseUri];
  for (const suffix of SIDECAR_SUFFIXES) {
    uris.push(`${databaseUri}${suffix}`);
  }

  for (const extra of [MIGRATING_SUFFIX, PLAINTEXT_SUFFIX]) {
    const extraUri = `${databaseUri}${extra}`;
    uris.push(extraUri);
    for (const suffix of SIDECAR_SUFFIXES) {
      uris.push(`${extraUri}${suffix}`);
    }
  }

  return uris;
}
