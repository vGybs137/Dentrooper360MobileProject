import assert from "node:assert/strict";

import { mergeClinicSwitcherRows } from "./mergeClinicSwitcher";

const server = ["clinic-a"];
const registry = ["clinic-a", "clinic-b"];

const online = mergeClinicSwitcherRows(server, registry, true);
const registryOnlyOnline = online.find((row) => row.customerId === "clinic-b");
assert.equal(registryOnlyOnline?.fromServer, false);
assert.equal(registryOnlyOnline?.isActive, false);
assert.equal(
  online.find((row) => row.customerId === "clinic-a")?.isActive,
  true,
);

const offline = mergeClinicSwitcherRows(server, registry, false);
assert.equal(
  offline.find((row) => row.customerId === "clinic-b")?.isActive,
  true,
);

console.log("mergeClinicSwitcher: all assertions passed");
