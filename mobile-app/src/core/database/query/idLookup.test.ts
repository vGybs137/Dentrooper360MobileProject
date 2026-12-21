import assert from "node:assert/strict";

import { chunkIds } from "./chunkIds";
import { ID_LOOKUP_CHUNK_SIZE } from "./idLookup.constants";
import { rawColumnId } from "./rawColumnId";
import { uniqueTrimmedIds } from "./uniqueTrimmedIds";

assert.deepEqual(uniqueTrimmedIds([null, undefined, "", "  ", "a", "a", " b "]), [
  "a",
  "b",
]);

assert.deepEqual(chunkIds([], 2), []);
assert.deepEqual(chunkIds(["a", "b", "c"], 2), [["a", "b"], ["c"]]);
assert.equal(chunkIds(Array.from({ length: 900 }, (_, index) => String(index))).length, 3);
assert.equal(chunkIds(["only"])[0]?.length, 1);
assert.ok(ID_LOOKUP_CHUNK_SIZE < 999);

assert.equal(rawColumnId({ _raw: { patient_id: " p1 " } }, "patient_id"), "p1");
assert.equal(rawColumnId({ _raw: { patient_id: "" } }, "patient_id"), null);
assert.equal(rawColumnId({ _raw: {} }, "patient_id"), null);

assert.throws(() => chunkIds(["a"], 0), /positive/);

console.log("idLookup: all assertions passed");
