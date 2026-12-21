import assert from "node:assert/strict";

import { CLINIC_SQLITE_KEY_STORAGE_KEY } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { escapeSqlString } from "./escapeSqlString";
import { fileUriToSqlitePath } from "./fileUriToSqlitePath";
import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";
import { splitDatabaseUri } from "./splitDatabaseUri";
import { sqliteOpenLocation } from "./sqliteOpenLocation";
import { sqlcipherAttachStatement } from "./sqlcipherAttachStatement";
import { toSqlcipherRawKeyPragma } from "./toSqlcipherRawKeyPragma";

const hex = "ab".repeat(32);

assert.equal(isClinicSqliteKeyHex(hex), true);
assert.equal(isClinicSqliteKeyHex(hex.toUpperCase()), false);
assert.equal(isClinicSqliteKeyHex(`${hex}00`), false);
assert.equal(isClinicSqliteKeyHex(hex.slice(0, 63)), false);
assert.equal(CLINIC_SQLITE_KEY_STORAGE_KEY, "clinic.sqliteKey.v1");

assert.deepEqual(
  clinicSqliteKeyStorageOptions({ WHEN_UNLOCKED_THIS_DEVICE_ONLY: 5 }),
  { keychainAccessible: 5 },
);
assert.deepEqual(Object.keys(clinicSqliteKeyStorageOptions({ WHEN_UNLOCKED_THIS_DEVICE_ONLY: 5 })), [
  "keychainAccessible",
]);

assert.equal(toSqlcipherRawKeyPragma(hex), `PRAGMA key = "x'${hex}'"`);
assert.throws(() => toSqlcipherRawKeyPragma("not-a-key"), /32-byte hex/);

assert.equal(
  fileUriToSqlitePath("file:///data/user/0/pkg/watermelon.db"),
  "/data/user/0/pkg/watermelon.db",
);
assert.equal(
  fileUriToSqlitePath("file:///var/mobile/Containers/Data/Application/x/Documents/clinic_a.db"),
  "/var/mobile/Containers/Data/Application/x/Documents/clinic_a.db",
);
assert.equal(
  fileUriToSqlitePath("file:///tmp/a%20b.db"),
  "/tmp/a b.db",
);

assert.deepEqual(splitDatabaseUri("file:///data/user/0/pkg/watermelon.db"), {
  directory: "file:///data/user/0/pkg",
  databaseName: "watermelon.db",
});
assert.deepEqual(
  sqliteOpenLocation("file:///data/user/0/pkg/watermelon.db"),
  {
    directory: "/data/user/0/pkg",
    databaseName: "watermelon.db",
  },
);

assert.equal(
  sqlcipherAttachStatement("/data/user/0/pkg/o'brien.db.migrating", "encrypted", hex),
  `ATTACH DATABASE '/data/user/0/pkg/o''brien.db.migrating' AS encrypted KEY "x'${hex}'"`,
);
assert.equal(escapeSqlString("a'b"), "a''b");

console.log("sqliteKeyFormat: all assertions passed");
