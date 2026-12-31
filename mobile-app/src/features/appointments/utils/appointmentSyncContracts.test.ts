import assert from "node:assert/strict";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const repoRoot = path.resolve(
  path.dirname(fileURLToPath(import.meta.url)),
  "../../../../..",
);

function readRepoFile(relativePath: string): string {
  return fs.readFileSync(path.join(repoRoot, relativePath), "utf8");
}

const pushRecord = readRepoFile(
  "backend-api/src/Clinic.Contracts/Sync/Mobile/Push/MobilePushAppointmentRecord.cs",
);
const pullRecord = readRepoFile(
  "backend-api/src/Clinic.Contracts/Sync/Mobile/Pull/MobilePullAppointmentRecord.cs",
);
const pushLocation = readRepoFile(
  "backend-api/src/Clinic.Contracts/Sync/Mobile/Push/MobilePushLocationRecord.cs",
);
const pullLocation = readRepoFile(
  "backend-api/src/Clinic.Contracts/Sync/Mobile/Pull/MobilePullLocationRecord.cs",
);
const applySql = readRepoFile(
  "sync-service/src/Dentrooper360SyncService.Wizard/sql/04_SP_ApplyAppointmentSync.sql",
);
const pushRepo = readRepoFile(
  "backend-api/src/Clinic.Infrastructure/Repositories/Sync/Mobile/Push/MobilePushSyncAppointmentRepository.cs",
);

assert.match(pushRecord, /public Guid\? PatientId/);
assert.match(pullRecord, /public Guid\? PatientId/);
assert.match(pushRecord, /JsonPropertyName\("start_time"\)/);
assert.match(pushRecord, /JsonPropertyName\("end_time"\)/);
assert.doesNotMatch(pushRecord, /ParentLocation|parent_location/);

assert.match(pushLocation, /name_en/);
assert.doesNotMatch(pushLocation, /Parent_Location|LocationType|parent_location/);
assert.doesNotMatch(pullLocation, /Parent_Location|LocationType|parent_location/);

assert.match(
  applySql,
  /OR @MobilePatientGuid IS NULL/,
  "Core apply currently requires a patient GUID (CAL-F-015)",
);
assert.match(applySql, /PatientMobileId/);

assert.match(pushRepo, /appointment\.StartTime = record\.StartTime/);
assert.match(pushRepo, /appointment\.EndTime = record\.EndTime/);
assert.doesNotMatch(
  pushRepo,
  /EndTime <= .*StartTime|end must be after start/i,
  "mobile push currently copies intervals without an end-after-start invariant (CAL-F-017)",
);

console.log("appointmentSyncContracts.test.ts: all tests passed");
