import assert from "node:assert/strict";

import { clinicExecutionContextMatches } from "./clinicExecutionContextMatch";

const databaseA = { id: "db-a" };
const databaseB = { id: "db-b" };

const captured = {
  customerId: "clinic-a",
  userId: "user-1",
  sessionEpoch: 4,
  database: databaseA,
};

const live = {
  customerId: "clinic-a",
  userId: "user-1",
  sessionEpoch: 4,
  database: databaseA,
  logoutInProgress: false,
};

assert.equal(clinicExecutionContextMatches(captured, live), true);
assert.equal(
  clinicExecutionContextMatches(captured, {
    ...live,
    customerId: "CLINIC-A",
  }),
  true,
);
assert.equal(
  clinicExecutionContextMatches(captured, { ...live, sessionEpoch: 5 }),
  false,
);
assert.equal(
  clinicExecutionContextMatches(captured, { ...live, customerId: "clinic-b" }),
  false,
);
assert.equal(
  clinicExecutionContextMatches(captured, { ...live, userId: "user-2" }),
  false,
);
assert.equal(
  clinicExecutionContextMatches(captured, { ...live, database: databaseB }),
  false,
);
assert.equal(
  clinicExecutionContextMatches(captured, { ...live, database: null }),
  false,
);
assert.equal(
  clinicExecutionContextMatches(captured, {
    ...live,
    logoutInProgress: true,
  }),
  false,
);

console.log("clinicExecutionContextMatch: all assertions passed");
