import assert from "node:assert/strict";

import { selectClinicSessionDatabase } from "./clinicSessionDatabase";

const clinic = "01a08792-e890-750c-be6d-a93b2abf43db";
const operatorA = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
const operatorB = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
const opened = { name: "opened" };
const stored = { name: "stored" };

assert.equal(
  selectClinicSessionDatabase({
    customerId: null,
    operatorId: operatorA,
    hasHydrated: true,
    readyCustomerId: null,
    readyOperatorId: null,
    stateDatabase: stored,
    managerCustomerId: clinic,
    managerOperatorId: operatorA,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    operatorId: operatorA,
    hasHydrated: true,
    readyCustomerId: null,
    readyOperatorId: null,
    stateDatabase: null,
    managerCustomerId: clinic.toUpperCase(),
    managerOperatorId: operatorA,
    managerDatabase: opened,
  }),
  opened,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    operatorId: operatorA,
    hasHydrated: false,
    readyCustomerId: null,
    readyOperatorId: null,
    stateDatabase: null,
    managerCustomerId: clinic,
    managerOperatorId: operatorA,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    operatorId: operatorA,
    hasHydrated: true,
    readyCustomerId: clinic,
    readyOperatorId: operatorA,
    stateDatabase: stored,
    managerCustomerId: "other-clinic",
    managerOperatorId: operatorA,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    operatorId: operatorA,
    hasHydrated: true,
    readyCustomerId: clinic,
    readyOperatorId: operatorA,
    stateDatabase: stored,
    managerCustomerId: clinic,
    managerOperatorId: operatorB,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    operatorId: operatorB,
    hasHydrated: true,
    readyCustomerId: clinic,
    readyOperatorId: operatorA,
    stateDatabase: stored,
    managerCustomerId: clinic,
    managerOperatorId: operatorA,
    managerDatabase: opened,
  }),
  null,
);

assert.equal(
  selectClinicSessionDatabase({
    customerId: clinic,
    operatorId: operatorA,
    hasHydrated: true,
    readyCustomerId: clinic,
    readyOperatorId: operatorA,
    stateDatabase: stored,
    managerCustomerId: null,
    managerOperatorId: null,
    managerDatabase: null,
  }),
  stored,
);

console.log("clinicSessionDatabase: all assertions passed");
