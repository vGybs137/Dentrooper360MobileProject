import assert from "node:assert/strict";

import {
  patientIdentityPhoneDigits,
  patientMatchesIdentity,
  type PatientIdentityFields,
  type PatientIdentityRecord,
} from "./patientIdentity";

const identity: PatientIdentityFields = {
  firstName: "Jane",
  fatherName: "Marie",
  lastName: "Doe",
  countryCode: "+961",
  phoneNumber: "70 123 456",
};

function patient(
  overrides: Partial<PatientIdentityRecord> = {},
): PatientIdentityRecord {
  return {
    firstName: "Jane",
    fatherName: "Marie",
    lastName: "Doe",
    countryCode: "+961",
    phoneNumber: "70123456",
    ...overrides,
  };
}

assert.equal(patientIdentityPhoneDigits(identity), "96170123456");
assert.equal(
  patientIdentityPhoneDigits({
    ...identity,
    countryCode: "",
    phoneNumber: "abc",
  }),
  "",
);

assert.equal(patientMatchesIdentity(patient(), identity), true);
assert.equal(
  patientMatchesIdentity(
    patient({
      firstName: "  JANE ",
      fatherName: "marie",
      lastName: "DOE",
      countryCode: "961",
      phoneNumber: "70-123-456",
    }),
    identity,
  ),
  true,
);
assert.equal(
  patientMatchesIdentity(patient(), {
    ...identity,
    firstName: "",
    lastName: "  ",
  }),
  false,
);
assert.equal(
  patientMatchesIdentity(
    patient({ firstName: null, fatherName: null, lastName: null }),
    {
      ...identity,
      firstName: " ",
      fatherName: "",
      lastName: "",
    },
  ),
  true,
);
assert.equal(patientMatchesIdentity(patient({ lastName: "Other" }), identity), false);
assert.equal(
  patientMatchesIdentity(patient({ phoneNumber: "70999999" }), identity),
  false,
);
assert.equal(
  patientMatchesIdentity(patient({ countryCode: "+33" }), identity),
  false,
);

console.log("patientDuplicate: all assertions passed");
