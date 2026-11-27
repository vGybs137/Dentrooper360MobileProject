import assert from "node:assert/strict";

import {
  mergeClinicRegistryEntry,
  type ClinicRegistryEntry,
} from "./clinicRegistryMerge";

function entry(
  overrides: Partial<ClinicRegistryEntry> = {},
): ClinicRegistryEntry {
  return {
    customerId: "clinic-a",
    dbName: "clinic_a",
    isWarm: true,
    lastOpenedAt: null,
    lastSuccessfulSyncAt: null,
    syncScope: null,
    scopeVersion: null,
    lastUserFullName: null,
    lastUserEmail: null,
    ...overrides,
  };
}

const merged = mergeClinicRegistryEntry(
  entry({ pendingRemoval: true }),
  entry(),
);
assert.equal(merged.pendingRemoval, true);

const cleared = mergeClinicRegistryEntry(
  entry({ pendingRemoval: false }),
  entry({ pendingRemoval: false }),
);
assert.equal(cleared.pendingRemoval, false);

const missing = mergeClinicRegistryEntry(entry(), entry());
assert.equal(missing.pendingRemoval, false);

console.log("clinicRegistryMerge: all assertions passed");
