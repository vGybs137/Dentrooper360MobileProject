import assert from "node:assert/strict";

import { canonicalOperatorId } from "./canonicalOperatorId";

assert.equal(canonicalOperatorId(null), null);
assert.equal(canonicalOperatorId("  "), null);
assert.equal(canonicalOperatorId("not-a-uuid"), null);
assert.equal(
  canonicalOperatorId("AAAAAAAA-AAAA-4AAA-8AAA-AAAAAAAAAAAA"),
  "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
);

console.log("canonicalOperatorId: all assertions passed");
