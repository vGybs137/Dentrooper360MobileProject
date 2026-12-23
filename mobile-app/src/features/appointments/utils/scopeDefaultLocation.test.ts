import assert from "node:assert/strict";

import { readScopedDefaultLocationId } from "./readScopedDefaultLocationId";
import { scopeDefaultLocationId } from "./scopeDefaultLocationId";

const assigned = scopeDefaultLocationId({
  storedLocationId: "loc-a",
  activeCustomerId: "CLINIC-A",
});
assert.equal(assigned.legacyLocationId, null);
assert.equal(assigned.byCustomer["clinic-a"], "loc-a");
assert.equal(
  readScopedDefaultLocationId(assigned.byCustomer, "clinic-b"),
  null,
);

const waiting = scopeDefaultLocationId({
  storedLocationId: "loc-a",
  activeCustomerId: undefined,
});
assert.equal(waiting.legacyLocationId, "loc-a");
assert.deepEqual(waiting.byCustomer, {});

const dropped = scopeDefaultLocationId({
  storedLocationId: "loc-a",
  activeCustomerId: null,
});
assert.equal(dropped.legacyLocationId, null);
assert.deepEqual(dropped.byCustomer, {});

const kept = scopeDefaultLocationId({
  storedLocationId: "loc-old",
  storedByCustomer: { "clinic-a": "loc-a" },
  activeCustomerId: "clinic-a",
});
assert.equal(kept.byCustomer["clinic-a"], "loc-a");
assert.equal(readScopedDefaultLocationId(kept.byCustomer, "CLINIC-A"), "loc-a");

console.log("scopeDefaultLocation: all assertions passed");
