import assert from "node:assert/strict";
import Module from "node:module";

import type { Database } from "@nozbe/watermelondb";

import type { AuthUser, ProviderSession } from "@/core/security";

const vault = new Map<string, string>();
const files = new Map<string, Uint8Array>();
const leftovers = new Set<string>();
const unreadable = new Set<string>();
const inaccessible = new Set<string>();
const storeFailures = new Set<string>();
let unsynced = false;
let filesLocked = false;
let delayKeyRead: Promise<void> | null = null;
let delayOpen: Promise<void> | null = null;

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
      getItemAsync: async (key: string) => {
        if (storeFailures.has(key)) {
          throw new Error("SecureStore unavailable");
        }
        if (delayKeyRead && key.startsWith("clinic.sqliteKey.v2.")) {
          await delayKeyRead;
        }
        return vault.get(key) ?? null;
      },
      setItemAsync: async (key: string, value: string) => {
        if (storeFailures.has(key)) {
          throw new Error("SecureStore unavailable");
        }
        vault.set(key, value);
      },
      deleteItemAsync: async (key: string) => {
        if (storeFailures.has(key)) {
          throw new Error("SecureStore unavailable");
        }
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
        const base = uri.split("/").pop() ?? "";
        const name = base.replace(
          /\.db(?:-wal|-shm|-journal|\.migrating|\.plaintext)?(?:-wal|-shm|-journal)?$/,
          "",
        );
        if (name) {
          files.delete(name);
          leftovers.delete(name);
        }
      },
      getFreeDiskStorageAsync: async () => 1024 * 1024 * 1024,
    };
  }
  return prevLoad.call(this, request, parent, isMain);
};

const CLINIC_A = "11111111-1111-4111-8111-111111111111";
const OPERATOR_A = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
const OPERATOR_B = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
const SHARED_PROVIDER = "provider-shared";
const ENCRYPTED_HEADER = Uint8Array.from({ length: 16 }, (_, index) => index + 1);

function user(operatorId: string): AuthUser {
  return {
    id: SHARED_PROVIDER,
    operatorId,
    customerId: CLINIC_A,
    fullName: "Operator",
    email: null,
    currencySymbol: null,
    color: null,
    syncScope: null,
    scopeVersion: null,
    roleName: "PROVIDER",
  };
}

function session(operatorId: string, token: string): ProviderSession {
  return {
    token,
    providerId: SHARED_PROVIDER,
    operatorId,
    customerId: CLINIC_A,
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

function inspectArtifacts(dbName: string) {
  if (inaccessible.has(dbName)) {
    return {
      main: "inaccessible" as const,
      header: null,
      leftoverPresent: leftovers.has(dbName),
      inaccessible: true,
      allConfirmedAbsent: false,
    };
  }
  if (unreadable.has(dbName)) {
    return {
      main: "unreadable" as const,
      header: null,
      leftoverPresent: leftovers.has(dbName),
      inaccessible: false,
      allConfirmedAbsent: false,
    };
  }
  const header = files.get(dbName) ?? null;
  const leftoverPresent = leftovers.has(dbName);
  if (!header) {
    return {
      main: leftoverPresent ? ("absent" as const) : ("absent" as const),
      header: null,
      leftoverPresent,
      inaccessible: false,
      allConfirmedAbsent: !leftoverPresent,
    };
  }
  return {
    main: "present" as const,
    header,
    leftoverPresent,
    inaccessible: false,
    allConfirmedAbsent: false,
  };
}

async function signIn(operatorId: string, token: string): Promise<void> {
  const { persistProviderSession } = await import(
    "../security/vault/persistProviderSession"
  );
  const { useAuthStore, useProviderSessionStore } = await import("@/core/security");
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC_A,
    user: user(operatorId),
    accessToken: "device-access",
    logoutInProgress: false,
    offlineAccessGranted: false,
  });
  useProviderSessionStore.setState({ logoutInProgress: false });
  assert.equal(
    await persistProviderSession(
      session(operatorId, token),
      useProviderSessionStore.getState().generation,
    ),
    true,
  );
  useProviderSessionStore.getState().setSession(session(operatorId, token));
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
  delayKeyRead = null;
  delayOpen = null;
  vault.clear();
  files.clear();
  leftovers.clear();
  unreadable.clear();
  inaccessible.clear();
  storeFailures.clear();
  bindClinicDatabaseOpener(async (dbName) => {
    if (delayOpen) {
      await delayOpen;
    }
    return fakeDatabase(dbName);
  });
  bindClinicSqliteFileProbe({
    readHeader: (dbName) => files.get(dbName) ?? null,
    inspectArtifacts,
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
  const { clinicSqliteEncryptionBindingName } = await import(
    "./sqlcipher/clinicSqliteEncryptionBindingName"
  );
  const {
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    CLINIC_SQLITE_OPERATOR_KEY_INDEX,
  } = await import("./sqlcipher/clinicSqliteKeyStorage.constants");
  const { clinicDatabaseManager } = await import("./ClinicDatabaseManager");
  const { readActiveOperatorScope } = await import("./readActiveOperatorScope");
  const { queuePendingClinicSqliteKeyDelete } = await import(
    "./queuePendingClinicSqliteKeyDelete"
  );
  const { flushPendingClinicSqliteKeyDeletes } = await import(
    "./flushPendingClinicSqliteKeyDeletes"
  );
  const { readClinicSqliteEncryptionBinding } = await import(
    "./sqlcipher/readClinicSqliteEncryptionBinding"
  );
  const { withOperatorClinicLifecycleLock } = await import(
    "./withOperatorClinicLifecycleLock"
  );
  const { operatorStoreKey } = await import("./operatorStoreKey");
  const { useProviderSessionStore } = await import("@/core/security");

  const dbA = clinicDbNameForOperator(CLINIC_A, OPERATOR_A);
  const keyNameA = clinicSqliteOperatorKeyName(CLINIC_A, OPERATOR_A);
  const bindingNameA = clinicSqliteEncryptionBindingName(CLINIC_A, OPERATOR_A);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const scopeA = readActiveOperatorScope();
  assert.ok(scopeA);
  await prepareClinicSqliteKey(dbA, scopeA);
  files.set(dbA, ENCRYPTED_HEADER);
  const binding = await readClinicSqliteEncryptionBinding(CLINIC_A, OPERATOR_A);
  assert.equal(binding?.version, "v2");
  assert.equal(binding?.dbName, dbA);
  assert.equal(vault.has(CLINIC_SQLITE_KEY_STORAGE_KEY), false);

  vault.delete(keyNameA);
  vault.set(CLINIC_SQLITE_KEY_STORAGE_KEY, "ab".repeat(32));
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, scopeA),
    /key is missing/,
  );
  assert.equal(vault.has(keyNameA), false);
  assert.equal(files.has(dbA), true);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const unknownScope = readActiveOperatorScope();
  assert.ok(unknownScope);
  files.set(dbA, ENCRYPTED_HEADER);
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, unknownScope),
    /encryption provenance is unknown/,
  );
  assert.equal(vault.has(keyNameA), false);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const legacyScope = readActiveOperatorScope();
  assert.ok(legacyScope);
  const legacyKey = "cd".repeat(32);
  vault.set(CLINIC_SQLITE_KEY_STORAGE_KEY, legacyKey);
  files.set(dbA, ENCRYPTED_HEADER);
  assert.equal(await prepareClinicSqliteKey(dbA, legacyScope), legacyKey);
  assert.equal(
    await readClinicSqliteEncryptionBinding(CLINIC_A, OPERATOR_A),
    null,
  );
  await clinicDatabaseManager.getOrOpen(CLINIC_A);
  assert.equal(
    (await readClinicSqliteEncryptionBinding(CLINIC_A, OPERATOR_A))?.version,
    "v1",
  );
  assert.equal(vault.has(keyNameA), false);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const malformedScope = readActiveOperatorScope();
  assert.ok(malformedScope);
  vault.set(keyNameA, "not-a-valid-key");
  files.set(dbA, ENCRYPTED_HEADER);
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, malformedScope),
    /malformed/,
  );
  assert.equal(vault.get(keyNameA), "not-a-valid-key");

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const storeScope = readActiveOperatorScope();
  assert.ok(storeScope);
  storeFailures.add(keyNameA);
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, storeScope),
    /SecureStore unavailable/,
  );
  storeFailures.delete(keyNameA);
  assert.equal(vault.has(keyNameA), false);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const unreadableScope = readActiveOperatorScope();
  assert.ok(unreadableScope);
  unreadable.add(dbA);
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, unreadableScope),
    /unreadable/,
  );
  assert.equal(vault.has(keyNameA), false);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const sidecarScope = readActiveOperatorScope();
  assert.ok(sidecarScope);
  leftovers.add(dbA);
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, sidecarScope),
    /encryption provenance is unknown|key is missing|could not be inspected/,
  );
  leftovers.delete(dbA);

  await resetRuntime();
  const [first, second] = await Promise.all([
    getOrCreateClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
    getOrCreateClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
  ]);
  assert.equal(first, second);

  vault.delete(CLINIC_SQLITE_OPERATOR_KEY_INDEX);
  await signIn(OPERATOR_A, "token-a");
  const repairScope = readActiveOperatorScope();
  assert.ok(repairScope);
  files.set(dbA, ENCRYPTED_HEADER);
  vault.set(
    bindingNameA,
    JSON.stringify({
      version: "v2",
      dbName: dbA,
      incarnation: "inc-repair",
    }),
  );
  assert.equal(await prepareClinicSqliteKey(dbA, repairScope), first);
  assert.equal(
    JSON.parse(vault.get(CLINIC_SQLITE_OPERATOR_KEY_INDEX) ?? "[]").includes(
      keyNameA,
    ),
    true,
  );

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const pendingScope = readActiveOperatorScope();
  assert.ok(pendingScope);
  const pendingKey = await prepareClinicSqliteKey(dbA, pendingScope);
  files.set(dbA, ENCRYPTED_HEADER);
  leftovers.add(dbA);
  const pendingBinding = await readClinicSqliteEncryptionBinding(
    CLINIC_A,
    OPERATOR_A,
  );
  assert.ok(pendingBinding);
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  filesLocked = true;
  await clinicDatabaseManager.deleteClinicData(CLINIC_A);
  assert.equal(await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A), pendingKey);
  filesLocked = false;
  leftovers.delete(dbA);
  files.delete(dbA);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const recreateScope = readActiveOperatorScope();
  assert.ok(recreateScope);
  const originalKey = await prepareClinicSqliteKey(dbA, recreateScope);
  files.set(dbA, ENCRYPTED_HEADER);
  const originalBinding = await readClinicSqliteEncryptionBinding(
    CLINIC_A,
    OPERATOR_A,
  );
  assert.ok(originalBinding);
  files.delete(dbA);
  vault.delete(keyNameA);
  vault.delete(bindingNameA);
  vault.delete(CLINIC_SQLITE_OPERATOR_KEY_INDEX);
  const recreated = await prepareClinicSqliteKey(dbA, recreateScope);
  files.set(dbA, ENCRYPTED_HEADER);
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  const recreatedBinding = await readClinicSqliteEncryptionBinding(
    CLINIC_A,
    OPERATOR_A,
  );
  assert.ok(recreatedBinding);
  assert.notEqual(recreated, originalKey);
  await queuePendingClinicSqliteKeyDelete({
    customerId: CLINIC_A,
    operatorId: OPERATOR_A,
    dbName: dbA,
    incarnation: originalBinding.incarnation,
  });
  await flushPendingClinicSqliteKeyDeletes();
  assert.equal(await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A), recreated);
  assert.equal(files.has(dbA), true);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const overlapScope = readActiveOperatorScope();
  assert.ok(overlapScope);
  const overlapKey = await prepareClinicSqliteKey(dbA, overlapScope);
  files.set(dbA, ENCRYPTED_HEADER);
  const overlapBinding = await readClinicSqliteEncryptionBinding(
    CLINIC_A,
    OPERATOR_A,
  );
  assert.ok(overlapBinding);
  await queuePendingClinicSqliteKeyDelete({
    customerId: CLINIC_A,
    operatorId: OPERATOR_A,
    dbName: dbA,
    incarnation: overlapBinding.incarnation,
  });
  files.delete(dbA);
  vault.delete(keyNameA);
  vault.delete(bindingNameA);
  const flushing = flushPendingClinicSqliteKeyDeletes();
  const recreating = prepareClinicSqliteKey(dbA, overlapScope);
  const [recreatedAfterFlush] = await Promise.all([recreating, flushing]);
  files.set(dbA, ENCRYPTED_HEADER);
  assert.equal(
    await readClinicSqliteOperatorKey(CLINIC_A, OPERATOR_A),
    recreatedAfterFlush,
  );
  assert.notEqual(recreatedAfterFlush, overlapKey);

  vault.set("clinic.pendingSqliteKeyDeletes.v1", "{not-json");
  await assert.rejects(
    () => flushPendingClinicSqliteKeyDeletes(),
    /malformed/,
  );
  vault.delete("clinic.pendingSqliteKeyDeletes.v1");

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const logoutScope = readActiveOperatorScope();
  assert.ok(logoutScope);
  let releaseRead: () => void = () => undefined;
  delayKeyRead = new Promise((resolve) => {
    releaseRead = resolve;
  });
  const logoutPrepare = prepareClinicSqliteKey(dbA, logoutScope);
  useProviderSessionStore.getState().beginLogout();
  useProviderSessionStore.setState({ session: null });
  clinicDatabaseManager.sealActiveAccess();
  releaseRead();
  await assert.rejects(
    () => logoutPrepare,
    /discarded after the operator session changed|signing out/,
  );
  useProviderSessionStore.getState().endLogout();
  delayKeyRead = null;

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  let releaseOpen: () => void = () => undefined;
  delayOpen = new Promise((resolve) => {
    releaseOpen = resolve;
  });
  const opening = clinicDatabaseManager.getOrOpen(CLINIC_A);
  const deleting = clinicDatabaseManager.deleteClinicData(CLINIC_A);
  await signIn(OPERATOR_A, "token-a-again");
  releaseOpen();
  await Promise.allSettled([opening, deleting]);
  delayOpen = null;
  const live = readActiveOperatorScope();
  assert.ok(live);
  assert.equal(live.operatorId, OPERATOR_A);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const lockScope = readActiveOperatorScope();
  assert.ok(lockScope);
  const storeKey = operatorStoreKey(CLINIC_A, OPERATOR_A);
  assert.ok(storeKey);
  let releaseLock: () => void = () => undefined;
  const held = withOperatorClinicLifecycleLock(storeKey, async () => {
    await new Promise<void>((resolve) => {
      releaseLock = resolve;
    });
    return "held";
  });
  let prepareStarted = false;
  const blockedPrepare = prepareClinicSqliteKey(dbA, lockScope).then((value) => {
    prepareStarted = true;
    return value;
  });
  await new Promise((resolve) => setTimeout(resolve, 20));
  assert.equal(prepareStarted, false);
  releaseLock();
  await held;
  const blockedKey = await blockedPrepare;
  assert.equal(blockedKey.length, 64);

  await signIn(OPERATOR_B, "token-b");
  const otherScope = readActiveOperatorScope();
  assert.ok(otherScope);
  await assert.rejects(
    () => prepareClinicSqliteKey(dbA, otherScope),
    /not bound to the signed-in operator/,
  );

  const { bindClinicDatabaseOpener } = await import("./clinicDatabaseOpener");
  const { bindClinicSqliteFileProbe } = await import(
    "./sqlcipher/clinicSqliteFileProbe"
  );
  bindClinicDatabaseOpener(null);
  bindClinicSqliteFileProbe(null);
  console.log("operatorSqliteLifecycleRemediation: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
