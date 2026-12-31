import assert from "node:assert/strict";

import { isPlaintextSqliteHeader } from "./sqliteHeader";
import { SQLITE_PLAINTEXT_HEADER } from "./sqliteHeader.constants";

const plaintext = Uint8Array.from(SQLITE_PLAINTEXT_HEADER, (character) =>
  character.charCodeAt(0),
);

assert.equal(plaintext.length, 16);
assert.equal(isPlaintextSqliteHeader(plaintext), true);
assert.equal(
  isPlaintextSqliteHeader(Uint8Array.from([...plaintext, 1, 2, 3])),
  true,
);

const encrypted = new Uint8Array(16);
encrypted.set(plaintext);
encrypted[0] = 0;
assert.equal(isPlaintextSqliteHeader(encrypted), false);
assert.equal(isPlaintextSqliteHeader(plaintext.slice(0, 15)), false);
assert.equal(isPlaintextSqliteHeader(new Uint8Array(0)), false);

const sqlcipherLike = Uint8Array.from({ length: 16 }, (_, index) => 0xa0 + index);
assert.equal(isPlaintextSqliteHeader(sqlcipherLike), false);
assert.equal(sqlcipherLike.length, 16);

console.log("sqliteHeader: all assertions passed");
