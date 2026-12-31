import assert from "node:assert/strict";
import Module from "node:module";

import type { Database } from "@nozbe/watermelondb";

import type { AuthUser, ProviderSession } from "@/core/security";

const vault = new Map<string, string>();
const files = new Map<string, Uint8Array>();
let unsynced = false;
let filesLocked = false;

const mod = Module as unknown as {
  _load: (request: string, parent: unknown, isMain: boolean) => unknown;
};
const prevLoad = mod._load;
mod._load = function stubStorageAndSqlite(request, parent, isMain) {
  if (request === "@nozbe/watermelondb/sync") {
    return {
      hasUnsyncedChanges: async () => unsynced,
    };
  }
  if (request === "expo") {
    return {};
  }
  if (request === "expo-asset") {
    return {
      Asset: { fromModule: () => ({ downloadAsync: async () => undefined }) },
    };
  }
  if (request === "expo-updates" || request === "expo-modules-core") {
    return {
      requireNativeModule: () => ({}),
      requireOptionalNativeModule: () => null,
      EventEmitter: class {},
      NativeModule: class {},
    };
  }
  if (request === "expo-secure-store") {
    return {
      WHEN_UNLOCKED_THIS_DEVICE_ONLY: "WHEN_UNLOCKED_THIS_DEVICE_ONLY",
      AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY: "AFTER_FIRST_UNLOCK_THIS_DEVICE_ONLY",
      getItemAsync: async (key: string) => vault.get(key) ?? null,
      setItemAsync: async (key: string, value: string) => {
        vault.set(key, value);
      },
      deleteItemAsync: async (key: string) => {
        vault.delete(key);
      },
    };
  }
  if (request === "expo-file-system/legacy") {
    return {
      documentDirectory: "file:///tmp/",
      getInfoAsync: async () => ({ exists: false }),
      readAsStringAsync: async () => "",
      writeAsStringAsync: async () => undefined,
      deleteAsync: async (uri: string) => {
        if (filesLocked) {
          return;
        }
        const name = uri.split("/").pop()?.replace(/\.db(?:-wal|-shm|-journal)?$/, "");
        if (name) {
          files.delete(name);
        }
      },
      getFreeDiskStorageAsync: async () => 1024 * 1024 * 1024,
    };
  }
  return prevLoad.call(this, request, parent, isMain);
};

const CLINIC_A = "11111111-1111-4111-8111-111111111111";
const CLINIC_B = "22222222-2222-4222-8222-222222222222";
const OPERATOR_A = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
const OPERATOR_B = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
const SHARED_PROVIDER = "provider-shared";
const ENCRYPTED_HEADER = Uint8Array.from({ length: 16 }, (_, index) => index + 1);
const PLAINTEXT_HEADER = Uint8Array.from("SQLite format 3\0", (character) =>
  character.charCodeAt(0),
);

function user(operatorId: string, customerId = CLINIC_A): AuthUser {
  return {
    id: SHARED_PROVIDER,
    operatorId,
    customerId,
    fullName: "Operator",
    email: null,
    currencySymbol: null,
    color: null,
    syncScope: null,
    scopeVersion: null,
    roleName: "PROVIDER",
  };
}

function session(
  operatorId: string,
  token: string,
  customerId = CLINIC_A,
): ProviderSession {
  return {
    token,
    providerId: SHARED_PROVIDER,
    operatorId,
    customerId,
    expiresAt: null,
    absoluteExpiresAt: null,
  };
}

function fakeDatabase(dbName: string): Database {
  return {
    dbName,
    adapter: {
      _dispatcher: {
        call: (
          _name: string,
          _args: unknown[],
          callback: (result: { error?: unknown }) => void,
        ) => callback({}),
      },
    },
  } as unknown as Database;
}

async function signIn(
  operatorId: string,
  token: string,
  customerId = CLINIC_A,
): Promise<void> {
  const { persistProviderSession } = await import(
    "../security/vault/persistProviderSession"
  );
  const { useAuthStore, useProviderSessionStore } = await import("@/core/security");
  useAuthStore.setState({
    hasHydrated: true,
    customerId,
    user: user(operatorId, customerId),
    accessToken: "device-access",
    logoutInProgress: false,
    offlineAccessGranted: false,
  });
  useProviderSessionStore.setState({ logoutInProgress: false });
  assert.equal(
    await persistProviderSession(
      session(operatorId, token, customerId),
      useProviderSessionStore.getState().generation,
    ),
    true,
  );
  useProviderSessionStore.getState().setSession(session(operatorId, token, customerId));
}

async function resetRuntime(): Promise<void> {
  const { clinicDatabaseManager } = await import("./ClinicDatabaseManager");
  const { bindClinicDatabaseOpener } = await import("./clinicDatabaseOpener");
  const { bindClinicSqliteFileProbe } = await import(
    "./sqlcipher/clinicSqliteFileProbe"
  );
  const { useAuthStore, useProviderSessionStore } = await import("@/core/security");
  unsynced = false;
  filesLocked = false;
  vault.clear();
  files.clear();
  bindClinicDatabaseOpener(async (dbName) => fakeDatabase(dbName));
  bindClinicSqliteFileProbe({
    readHeader: (dbName) => files.get(dbName) ?? null,
    inspectArtifacts: (dbName) => {
      const header = files.get(dbName) ?? null;
      if (!header) {
        return {
          main: "absent",
          header: null,
          leftoverPresent: false,
          inaccessible: false,
          allConfirmedAbsent: true,
        };
      }
      return {
        main: "present",
        header,
        leftoverPresent: false,
        inaccessible: false,
        allConfirmedAbsent: false,
      };
    },
  });
  useProviderSessionStore.setState({
    session: null,
    logoutInProgress: false,
  });
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC_A,
    user: null,
    accessToken: "device-access",
    logoutInProgress: false,
    offlineAccessGranted: false,
    sessionEpoch: 1,
  });
  await clinicDatabaseManager.releaseOpenDatabases();
}

async function main(): Promise<void> {
  const { clinicDbNameForOperator } = await import("./clinicDbNames");
  const { prepareClinicSqliteKey } = await import(
    "./sqlcipher/prepareClinicSqliteKey"
  );
  const { getOrCreateClinicSqliteOperatorKey } = await import(
    "./sqlcipher/getOrCreateClinicSqliteOperatorKey"
  );
  const { readClinicSqliteOperatorKey } = await import(
    "./sqlcipher/readClinicSqliteOperatorKey"
  );
  const { clinicSqliteOperatorKeyName } = await import(
    "./sqlcipher/clinicSqliteOperatorKeyName"
  );
  const { CLINIC_SQLITE_KEY_STORAGE_KEY } = await import(
    "./sqlcipher/clinicSqliteKeyStorage.constants"
  );
  const { clinicDatabaseManager } = await import("./ClinicDatabaseManager");
  const { readActiveOperatorScope } = await import("./readActiveOperatorScope");
  const { queuePendingClinicSqliteKeyDelete } = await import(
    "./queuePendingClinicSqliteKeyDelete"
  );
  const { flushPendingClinicSqliteKeyDeletes } = await import(
    "./flushPendingClinicSqliteKeyDeletes"
  );
  const { useProviderSessionStore } = await import("@/core/security");

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const scopeA = readActiveOperatorScope();
  assert.ok(scopeA);
  const dbA = clinicDbNameForOperator(CLINIC_A, OPERATOR_A);
  const keyA = await prepareClinicSqliteKey(dbA, scopeA);
  files.set(dbA, ENCRYPTED_HEADER);
  assert.equal(keyA.length, 64);
  assert.equal(
    vault.has(clinicSqliteOperatorKeyName(CLINIC_A, OPERATOR_A)),
    true,
  );
  assert.equal(vault.has(CLINIC_SQLITE_KEY_STORAGE_KEY), false);

  await signIn(OPERATOR_B, "token-b");
  const scopeB = readActiveOperatorScope();
  assert.ok(scopeB);
  const dbB = clinicDbNameForOperator(CLINIC_A, OPERATOR_B);
  const keyB = await prepareClinicSqliteKey(dbB, scopeB);
  files.set(dbB, ENCRYPTED_HEADER);
  assert.notEqual(keyA, keyB);
  assert.equal(await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A), keyA);

  await signIn(OPERATOR_A, "token-a-clinic-b", CLINIC_B);
  const scopeClinicB = readActiveOperatorScope();
  assert.ok(scopeClinicB);
  const dbClinicB = clinicDbNameForOperator(CLINIC_B, OPERATOR_A);
  const keyClinicB = await prepareClinicSqliteKey(dbClinicB, scopeClinicB);
  assert.notEqual(keyClinicB, keyA);
  assert.notEqual(
    clinicSqliteOperatorKeyName(CLINIC_A, OPERATOR_A),
    clinicSqliteOperatorKeyName(CLINIC_B, OPERATOR_A),
  );

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const [first, second] = await Promise.all([
    getOrCreateClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
    getOrCreateClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
  ]);
  assert.equal(first, second);

  const persisted = await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A);
  useProviderSessionStore.getState().beginLogout();
  clinicDatabaseManager.sealActiveAccess();
  useProviderSessionStore.getState().endLogout();
  await signIn(OPERATOR_A, "token-a-again");
  const restoredScope = readActiveOperatorScope();
  assert.ok(restoredScope);
  files.set(clinicDbNameForOperator(CLINIC_A, OPERATOR_A), ENCRYPTED_HEADER);
  assert.equal(
    await prepareClinicSqliteKey(
      clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
      restoredScope,
    ),
    persisted,
  );

  await assert.rejects(
    () =>
      prepareClinicSqliteKey(
        clinicDbNameForOperator(CLINIC_A, OPERATOR_B),
        restoredScope,
      ),
    /not bound to the signed-in operator/,
  );

  const staleScope = restoredScope;
  await signIn(OPERATOR_B, "token-b");
  await assert.rejects(
    () =>
      prepareClinicSqliteKey(
        clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
        staleScope,
      ),
    /discarded after the operator session changed/,
  );

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const missingKeyScope = readActiveOperatorScope();
  assert.ok(missingKeyScope);
  files.set(clinicDbNameForOperator(CLINIC_A, OPERATOR_A), ENCRYPTED_HEADER);
  await assert.rejects(
    () =>
      prepareClinicSqliteKey(
        clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
        missingKeyScope,
      ),
    /encryption provenance is unknown|key is missing/,
  );
  assert.equal(
    vault.has(clinicSqliteOperatorKeyName(CLINIC_A, OPERATOR_A)),
    false,
  );
  assert.equal(
    files.has(clinicDbNameForOperator(CLINIC_A, OPERATOR_A)),
    true,
  );

  files.set(clinicDbNameForOperator(CLINIC_A, OPERATOR_A), PLAINTEXT_HEADER);
  await assert.rejects(
    () =>
      prepareClinicSqliteKey(
        clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
        missingKeyScope,
      ),
    /plaintext clinic database/,
  );

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const legacyScope = readActiveOperatorScope();
  assert.ok(legacyScope);
  const legacyKey = "ab".repeat(32);
  vault.set(CLINIC_SQLITE_KEY_STORAGE_KEY, legacyKey);
  files.set(clinicDbNameForOperator(CLINIC_A, OPERATOR_A), ENCRYPTED_HEADER);
  assert.equal(
    await prepareClinicSqliteKey(
      clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
      legacyScope,
    ),
    legacyKey,
  );
  assert.equal(
    vault.has(clinicSqliteOperatorKeyName(CLINIC_A, OPERATOR_A)),
    false,
  );
  assert.equal(vault.get(CLINIC_SQLITE_KEY_STORAGE_KEY), legacyKey);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const pendingScope = readActiveOperatorScope();
  assert.ok(pendingScope);
  const pendingKey = await prepareClinicSqliteKey(
    clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
    pendingScope,
  );
  files.set(clinicDbNameForOperator(CLINIC_A, OPERATOR_A), ENCRYPTED_HEADER);
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  unsynced = true;
  await assert.rejects(
    () => clinicDatabaseManager.deleteClinicData(CLINIC_A),
    /unsynced local changes/,
  );
  assert.equal(
    await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
    pendingKey,
  );

  unsynced = false;
  await clinicDatabaseManager.deleteClinicData(CLINIC_A);
  assert.equal(await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A), null);
  assert.equal(
    files.has(clinicDbNameForOperator(CLINIC_A, OPERATOR_A)),
    false,
  );

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const interruptScope = readActiveOperatorScope();
  assert.ok(interruptScope);
  const interruptKey = await prepareClinicSqliteKey(
    clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
    interruptScope,
  );
  const interruptDb = clinicDbNameForOperator(CLINIC_A, OPERATOR_A);
  files.set(interruptDb, ENCRYPTED_HEADER);
  filesLocked = true;
  await queuePendingClinicSqliteKeyDelete({
    customerId: CLINIC_A,
    operatorId: OPERATOR_A,
    dbName: interruptDb,
    incarnation: "unbound",
  });
  await flushPendingClinicSqliteKeyDeletes();
  assert.equal(
    await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
    interruptKey,
  );
  filesLocked = false;
  files.delete(interruptDb);
  await flushPendingClinicSqliteKeyDeletes();
  assert.equal(await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A), null);

  const { bindClinicDatabaseOpener } = await import("./clinicDatabaseOpener");
  const { bindClinicSqliteFileProbe } = await import(
    "./sqlcipher/clinicSqliteFileProbe"
  );
  bindClinicDatabaseOpener(null);
  bindClinicSqliteFileProbe(null);
  console.log("operatorSqliteKeyLifecycle: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
