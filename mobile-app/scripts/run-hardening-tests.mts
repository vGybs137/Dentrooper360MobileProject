import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import path from "node:path";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

const tests = [
  "src/database/clinicSyncLock.test.ts",
  "src/database/sqlcipher/recordIdCache.test.ts",
  "src/database/sqlcipher/sqliteHeader.test.ts",
  "src/database/sqlcipher/sqliteKeyFormat.test.ts",
  "src/database/warmClinicPolicy.test.ts",
  "src/database/readAccessTokenCustomerId.test.ts",
  "src/helpers/auth/customerId.test.ts",
  "src/helpers/auth/parseValidatedQrPayload.test.ts",
  "src/helpers/auth/pairPayload.test.ts",
  "src/helpers/auth/sessionUser.test.ts",
  "src/helpers/auth/sessionLock.test.ts",
  "src/helpers/auth/refreshFailure.test.ts",
  "src/helpers/auth/mergeClinicSwitcher.test.ts",
  "src/database/clinicRegistryMerge.test.ts",
  "src/helpers/schedule/scopeDefaultLocation.test.ts",
  "src/database/sortClinicsByLru.test.ts",
  "src/constants/apiBaseUrl.test.ts",
  "src/constants/multiClinicFlags.test.ts",
  "src/security/biometric/shouldLockSession.test.ts",
  "src/security/gates/authGate.test.ts",
  "src/services/tokenRefreshPolicy.test.ts",
  "src/security/session/sessionVaultPersist.test.ts",
  "src/session/deviceLogoutCore.test.ts",
  "src/security/rbac/authRole.test.ts",
  "src/hooks/data/idLookup.test.ts",
  "src/helpers/patients/patientSuggestionQuery.test.ts",
  "src/helpers/patients/patientDuplicate.test.ts",
  "src/helpers/patients/deletePatient.test.ts",
  "src/helpers/schedule/calendar/pagerWindow.test.ts",
  "src/helpers/schedule/createAppointment.test.ts",
  "src/api/unauthorizedRetry.test.ts",
  "src/api/httpClientUnauthorizedRetry.test.ts",
  "src/api/httpLogRedaction.test.ts",
  "src/types/errors/clinicContextChanged.test.ts",
  "src/session/clinicExecutionContextMatch.test.ts",
  "src/helpers/sync/syncRetry.test.ts",
  "src/helpers/sync/offlineHelpers.test.ts",
  "src/helpers/sync/clinicalPull.test.ts",
  "src/providers/clinicSessionDatabase.test.ts",
];

const tsconfig = path.join(root, "tsconfig.json");

let failed = false;

for (const relative of tests) {
  const absolute = path.join(root, relative);
  // Quote paths — workspace directory contains spaces on Windows.
  // --tsconfig loads compilerOptions.paths so @/ resolves in these scripts.
  const result = spawnSync(
    `npx --yes tsx --tsconfig "${tsconfig}" "${absolute}"`,
    {
      cwd: root,
      stdio: "inherit",
      env: process.env,
      shell: true,
    },
  );

  if (result.status !== 0) {
    failed = true;
    console.error(`FAILED ${relative}`);
  }
}

if (failed) {
  process.exit(1);
}

console.log("hardening: all mobile unit tests passed");
