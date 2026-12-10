import assert from "node:assert/strict";

import { selectClinicSessionDatabase } from "./clinicSessionDatabase";

const clinic = "01a08792-e890-750c-be6d-a93b2abf43db";
const opened = { name: "opened" };
const stored = { name: "stored" };

assert.equal(
  selectClinicSessionDatabase({
    customerId: null,
    hasHydrated: true,
    readyCustomerId: null,
    stateDatabase: stored,
    managerCustomerId: clinic,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    hasHydrated: true,
    readyCustomerId: null,
    stateDatabase: null,
    managerCustomerId: clinic.toUpperCase(),
    managerDatabase: opened,
  }),
  opened,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    hasHydrated: false,
    readyCustomerId: null,
    stateDatabase: null,
    managerCustomerId: clinic,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    hasHydrated: true,
    readyCustomerId: clinic,
    stateDatabase: stored,
    managerCustomerId: "other-clinic",
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    hasHydrated: true,
    readyCustomerId: clinic,
    stateDatabase: stored,
    managerCustomerId: null,
    managerDatabase: null,
  }),
  stored,
);

console.log("clinicSessionDatabase: all assertions passed");
