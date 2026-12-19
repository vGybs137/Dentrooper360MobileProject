import assert from "node:assert/strict";

import { hasOutstandingPatientBalance } from "./patientOutstandingBalance";

assert.equal(hasOutstandingPatientBalance(0), false);
assert.equal(hasOutstandingPatientBalance(null), false);
assert.equal(hasOutstandingPatientBalance(undefined), false);
assert.equal(hasOutstandingPatientBalance(-12.5), false);
assert.equal(hasOutstandingPatientBalance(0.01), true);
assert.equal(hasOutstandingPatientBalance(25), true);

console.log("deletePatient: all assertions passed");
