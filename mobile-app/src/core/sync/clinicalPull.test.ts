import assert from "node:assert/strict";

import { ApiError } from "@/core/api";

import type { MobilePullResponse } from "./types";

import { backfillPhotosWithoutFailingSync } from "./backfillPhotosWithoutFailingSync";
import type { PatientPhotoCursor } from "./patientPhotoPages.types";
import { pullClinicalChanges } from "./pullClinicalChanges";
import { stripProfilePhotos } from "./stripProfilePhotos";
import { syncPatientPhotoPages } from "./syncPatientPhotoPages";

function page(
  partial: Partial<MobilePullResponse> & Pick<MobilePullResponse, "timestamp">,
): MobilePullResponse {
  return {
    changes: {},
    appliedSyncScope: "full_clinic",
    scopeVersion: 1,
    hasMore: false,
    nextPatientId: null,
    ...partial,
  };
}

async function testClinicalPagesKeepTheFirstTimestampAndDropPhotos(): Promise<void> {
  const requests: (string | null | undefined)[] = [];
  const result = await pullClinicalChanges(
    { customerId: "clinic", lastPulledAt: 0, schemaVersion: 1 },
    async (request) => {
      requests.push(request.patientAfterId);
      assert.equal(request.includeProfilePhotos, false);
      assert.equal(request.limit, 200);

      if (!request.patientAfterId) {
        return page({
          timestamp: 100,
          hasMore: true,
          nextPatientId: "patient-1",
          changes: {
            locations: {
              created: [{ id: "location-1", name_en: "Main" }],
              updated: [],
              deleted: [],
            },
            patients: {
              created: [{ id: "patient-1", first_name: "Pat", profile_photo: null }],
              updated: [],
              deleted: [],
            },
          },
        });
      }

      return page({
        timestamp: 250,
        changes: {
          patients: {
            created: [{ id: "patient-2", first_name: "Sam", profile_photo: "AQID" }],
            updated: [],
            deleted: [],
          },
        },
      });
    },
  );

  assert.deepEqual(requests, [null, "patient-1"]);
  assert.equal(result.timestamp, 100);
  assert.equal(result.changes.locations?.created.length, 1);
  assert.equal(result.changes.patients?.created.length, 2);
  assert.equal("profile_photo" in (result.changes.patients?.created[0] ?? {}), false);
  assert.equal("profile_photo" in (result.changes.patients?.created[1] ?? {}), false);
}

function testStripRemovesOnlyThePhotoField(): void {
  const changes = stripProfilePhotos({
    patients: {
      created: [{ id: "patient-1", first_name: "Pat", profile_photo: "AQID" }],
      updated: [],
      deleted: [],
    },
  });

  assert.deepEqual(changes.patients?.created[0], {
    id: "patient-1",
    first_name: "Pat",
  });
}

async function testPhotoTimeoutDoesNotRetryTheClinicalPull(): Promise<void> {
  let clinicalCalls = 0;

  async function runSynchronizeOnce(): Promise<void> {
    clinicalCalls += 1;
    await backfillPhotosWithoutFailingSync(async () => {
      throw new ApiError("timeout", 0);
    });
  }

  async function runSynchronizeWithRetries(): Promise<void> {
    try {
      await runSynchronizeOnce();
    } catch (error) {
      if (error instanceof ApiError && error.status === 0) {
        await runSynchronizeOnce();
      } else {
        throw error;
      }
    }
  }

  await runSynchronizeWithRetries();
  assert.equal(clinicalCalls, 1);
}

async function testPhotoPageSavesTheCursorBeforeTheNextTimeout(): Promise<void> {
  const saved: PatientPhotoCursor[] = [];
  let fetches = 0;

  await assert.rejects(
    syncPatientPhotoPages({
      loadCursor: async () => null,
      saveCursor: async (cursor) => {
        saved.push(cursor);
      },
      fetchPage: async () => {
        fetches += 1;
        if (fetches === 1) {
          return {
            photos: [{ id: "patient-1", profilePhoto: "AQID" }],
            hasMore: true,
            nextPatientId: "patient-1",
            updatedAfter: 50,
          };
        }

        throw new ApiError("timeout", 0);
      },
      apply: async () => {},
      now: () => 0,
      budgetMs: 15_000,
    }),
  );

  assert.equal(fetches, 2);
  assert.deepEqual(saved, [{ updatedAfter: 50, afterPatientId: "patient-1" }]);
}

async function main(): Promise<void> {
  await testClinicalPagesKeepTheFirstTimestampAndDropPhotos();
  testStripRemovesOnlyThePhotoField();
  await testPhotoTimeoutDoesNotRetryTheClinicalPull();
  await testPhotoPageSavesTheCursorBeforeTheNextTimeout();
  console.log("clinicalPull: all assertions passed");
}

void main();
