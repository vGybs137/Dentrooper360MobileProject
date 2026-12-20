import assert from "node:assert/strict";

import {
  PATIENT_SUGGESTION_CANDIDATE_LIMIT,
  patientSuggestionLikePatterns,
} from "./patientSuggestionQuery";

assert.deepEqual(patientSuggestionLikePatterns(""), []);
assert.deepEqual(patientSuggestionLikePatterns("a"), []);
assert.deepEqual(patientSuggestionLikePatterns("  ja  "), ["%ja%"]);
assert.deepEqual(patientSuggestionLikePatterns("Jane Doe"), [
  "%Jane Doe%",
  "%Jane%",
  "%Doe%",
]);
assert.deepEqual(patientSuggestionLikePatterns("100%_match"), ["%100match%"]);
assert.ok(PATIENT_SUGGESTION_CANDIDATE_LIMIT >= 8);
assert.ok(PATIENT_SUGGESTION_CANDIDATE_LIMIT <= 100);

console.log("patientSuggestionQuery: all assertions passed");
