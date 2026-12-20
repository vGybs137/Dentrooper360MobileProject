import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";
import path from "node:path";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

const tests = [
  "src/core/database/clinicSyncLock.test.ts",
  "src/core/database/sqlcipher/recordIdCache.test.ts",
  "src/core/database/sqlcipher/sqliteHeader.test.ts",
  "src/core/database/sqlcipher/sqliteKeyFormat.test.ts",
  "src/core/database/warmClinicPolicy.test.ts",
  "src/core/database/readAccessTokenCustomerId.test.ts",
  "src/helpers/auth/customerId.test.ts",
  "src/features/onboarding/utils/parseValidatedQrPayload.test.ts",
  "src/features/onboarding/api/pairPayload.test.ts",
  "src/core/session/sessionUser.test.ts",
  "src/core/session/rememberActiveClinicSession.test.ts",
  "src/localization/currency.test.ts",
  "src/core/security/session/sessionLock.test.ts",
  "src/core/session/refresh/refreshFailure.test.ts",
  "src/features/clinics/utils/mergeClinicSwitcher.test.ts",
  "src/core/database/clinicRegistryMerge.test.ts",
  "src/features/appointments/utils/scopeDefaultLocation.test.ts",
  "src/core/database/sortClinicsByLru.test.ts",
  "src/core/api/constants/apiBaseUrl.test.ts",
  "src/constants/multiClinicFlags.test.ts",
  "src/core/security/biometric/shouldLockSession.test.ts",
  "src/core/security/gates/authGate.test.ts",
  "src/core/session/refresh/tokenRefreshPolicy.test.ts",
  "src/core/security/session/sessionVaultPersist.test.ts",
  "src/core/security/session/deviceLogoutCore.test.ts",
  "src/core/security/rbac/authRole.test.ts",
  "src/core/database/query/idLookup.test.ts",
  "src/features/patients/utils/patientSuggestionQuery.test.ts",
  "src/features/appointments/utils/calendar/pagerWindow.test.ts",
  "src/features/patients/services/addPatientAppointmentBinding.test.ts",
  "src/features/patients/services/patientScheduleBinding.test.ts",  "src/core/sync/syncRetry.test.ts",
  "src/core/sync/clinicalPull.test.ts",
  "src/bootstrap/providers/clinicSessionDatabase.test.ts",
  "src/bootstrap/startup/resolveStartupStep.test.ts",
  "src/core/sync/networkError.test.ts",
  "src/features/appointments/quick-add/parseQuickAddAppointment.test.ts",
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
