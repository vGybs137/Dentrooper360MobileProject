import { spawnSync } from "node:child_process";
import { fileURLToPath, pathToFileURL } from "node:url";
import path from "node:path";

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");

const tests = [
  "src/core/database/clinicSyncLock.test.ts",
  "src/core/database/sqlcipher/RecordIdCache.test.ts",
  "src/core/database/sqlcipher/sqliteHeader.test.ts",
  "src/core/database/sqlcipher/sqliteKeyFormat.test.ts",
  "src/core/database/warmClinicPolicy.test.ts",
  "src/core/database/readAccessTokenCustomerId.test.ts",
  "src/shared/utils/customerId.test.ts",
  "src/features/onboarding/utils/parseValidatedQrPayload.test.ts",
  "src/core/session/api/pairPayload.test.ts",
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
  "src/shared/config/multiClinicFlags.test.ts",
  "src/core/security/biometric/shouldLockSession.test.ts",
  "src/core/security/gates/authGate.test.ts",
  "src/core/session/refresh/tokenRefreshPolicy.test.ts",
  "src/core/security/session/sessionVaultPersist.test.ts",
  "src/core/security/session/deviceLogoutCore.test.ts",
  "src/core/security/rbac/authRole.test.ts",
  "src/core/database/query/idLookup.test.ts",
  "src/features/patients/utils/patientSuggestionQuery.test.ts",
  "src/features/appointments/utils/calendar/pagerWindow.test.ts",
  "src/features/appointments/utils/calendar/clipEventToDay.test.ts",
  "src/features/appointments/utils/calendar/calendarDateMath.test.ts",
  "src/features/appointments/utils/calendar/calendarDstBoundaries.test.ts",
  "src/features/appointments/utils/calendar/buildDayViewWindow.test.ts",
  "src/features/appointments/utils/calendar/buildMonthGrid.test.ts",
  "src/features/appointments/utils/calendar/timed-event-layout/overlap.test.ts",
  "src/features/appointments/utils/calendar/timed-event-layout/assignColumns.test.ts",
  "src/features/appointments/utils/calendar/timed-event-layout/layoutTimedDayColumn.test.ts",
  "src/features/appointments/components/timed-grid/layoutDayColumnEvents.test.ts",
  "src/features/appointments/components/timed-grid/snapMinutesToGrid.test.ts",
  "src/features/appointments/utils/monthViewLayout.test.ts",
  "src/features/appointments/utils/scheduleEvents.test.ts",
  "src/features/appointments/utils/workingHoursAvailability.test.ts",
  "src/features/appointments/utils/buildMonthDayMap.test.ts",
  "src/features/appointments/utils/buildWeekDayMap.test.ts",
  "src/features/appointments/utils/appointmentQueryPredicates.test.ts",
  "src/features/appointments/utils/appointmentCreateValidation.test.ts",
  "src/features/appointments/utils/appointmentSyncContracts.test.ts",
  "src/features/appointments/utils/legacyCalendarSourceDefects.test.ts",
  "src/features/appointments/utils/buildCalendarPerformanceFixture.test.ts",
  "src/features/appointments/utils/calendarPerformanceIsolation.test.ts",
  "src/features/appointments/utils/calendarPerformanceProbeTrackers.test.ts",
  "src/features/appointments/utils/calendarPerformanceSyncIsolation.test.ts",
  "src/features/appointments/utils/calendarPerformanceSubscriptionProbe.test.ts",
  "src/features/patients/utils/addPatientFormGates.test.ts",
  "src/core/database/appointmentSchemaContract.test.ts",
  "src/features/patients/services/addPatientAppointmentBinding.test.ts",
  "src/features/patients/services/patientScheduleBinding.test.ts",
  "src/core/sync/syncRetry.test.ts",
  "src/core/sync/clinicalPull.test.ts",
  "src/bootstrap/providers/clinicSessionDatabase.test.ts",
  "src/bootstrap/startup/resolveStartupStep.test.ts",
  "src/core/sync/networkError.test.ts",
  "src/features/appointments/quick-add/parseQuickAddAppointment.test.ts",
  "src/core/api/classifyAuthFailure.test.ts",
  "src/core/session/refresh/scopedRequestRetry.test.ts",
  "src/core/session/refresh/refreshRecovery.test.ts",
  "src/core/session/api/switchClinicSession.test.ts",
  "src/core/session/runBiometricLogin.test.ts",
  "src/core/security/session/providerLogout.test.ts",
  "src/core/security/session/providerSessionRestore.test.ts",
  "src/core/session/phase5SessionIsolation.test.ts",
  "src/core/session/finalAcceptanceHardening.test.ts",
];

const tsconfig = path.join(root, "tsconfig.json");
const preload = pathToFileURL(
  path.join(root, "scripts", "hardening-test-preload.mjs"),
).href;

let failed = false;

for (const relative of tests) {
  const absolute = path.join(root, relative);
  // Reuse the active tsx Node runtime and preload native module stubs so
  // public barrel imports (`@/shared`, `@/core/api`, etc.) load cleanly in Node.
  const result = spawnSync(
    process.execPath,
    [...process.execArgv, "--import", preload, absolute],
    {
      cwd: root,
      stdio: "inherit",
      env: {
        ...process.env,
        TSX_TSCONFIG_PATH: tsconfig,
        ...(relative.includes("clipEventToDay.test.ts") ||
        relative.includes("calendarDstBoundaries.test.ts")
          ? { TZ: "America/New_York" }
          : {}),
      },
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
