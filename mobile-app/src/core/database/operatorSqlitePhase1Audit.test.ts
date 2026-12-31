import assert from "node:assert/strict";
import Module from "node:module";

import type { Database } from "@nozbe/watermelondb";

import type { AuthUser, ProviderSession } from "@/core/security";

const vault = new Map<string, string>();
const files = new Map<string, Uint8Array>();
let unsynced = false;
let delayPendingWrite: Promise<void> | null = null;
let delayWrite: Promise<void> | null = null;
let delayInspect: Promise<void> | null = null;
let writeStarted = 0;
let writeFinished = 0;

const mod = Module as unknown as {
  _load: (request: string, parent: unknown, isMain: boolean) => unknown;
};
const prevLoad = mod._load;
mod._load = function stubStorageAndSqlite(request, parent, isMain) {
  if (request === "@nozbe/watermelondb/sync") {
    return {
      hasUnsyncedChanges: async () => {
        if (delayInspect) {
          await delayInspect;
        }
        return unsynced;
      },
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
        if (
          delayPendingWrite &&
          (key === "clinic.pendingSqliteDeletes.v1" ||
            key === "clinic.pendingSqliteKeyDeletes.v1")
        ) {
          await delayPendingWrite;
        }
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
        const base = uri.split("/").pop() ?? "";
        const name = base.replace(
          /\.db(?:-wal|-shm|-journal|\.migrating|\.plaintext)?(?:-wal|-shm|-journal)?$/,
          "",
        );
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
    write: async (work: () => Promise<void>) => {
      writeStarted += 1;
      if (delayWrite) {
        await delayWrite;
      }
      await work();
      writeFinished += 1;
    },
    batch: async () => undefined,
  } as unknown as Database;
}

function inspectArtifacts(dbName: string) {
  const header = files.get(dbName) ?? null;
  if (!header) {
    return {
      main: "absent" as const,
      header: null,
      leftoverPresent: false,
      inaccessible: false,
      allConfirmedAbsent: true,
    };
  }
  return {
    main: "present" as const,
    header,
    leftoverPresent: false,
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
  delayPendingWrite = null;
  delayWrite = null;
  delayInspect = null;
  writeStarted = 0;
  writeFinished = 0;
  vault.clear();
  files.clear();
  bindClinicDatabaseOpener(async (dbName) => fakeDatabase(dbName));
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
  const { readClinicSqliteEncryptionBinding } = await import(
    "./sqlcipher/readClinicSqliteEncryptionBinding"
  );
  const { clinicDatabaseManager } = await import("./ClinicDatabaseManager");
  const { readActiveOperatorScope } = await import("./readActiveOperatorScope");
  const { queuePendingClinicSqliteDeletes } = await import(
    "./queuePendingClinicSqliteDeletes"
  );
  const { queuePendingClinicSqliteKeyDelete } = await import(
    "./queuePendingClinicSqliteKeyDelete"
  );
  const { readPendingClinicSqliteDeletes } = await import(
    "./readPendingClinicSqliteDeletes"
  );
  const { readPendingClinicSqliteKeyDeletes } = await import(
    "./readPendingClinicSqliteKeyDeletes"
  );
  const { cancelPendingClinicSqliteDeletes } = await import(
    "./cancelPendingClinicSqliteDeletes"
  );
  const { CLINIC_SQLITE_KEY_STORAGE_KEY } = await import(
    "./sqlcipher/clinicSqliteKeyStorage.constants"
  );

  const dbA = clinicDbNameForOperator(CLINIC_A, OPERATOR_A);
  const dbB = clinicDbNameForOperator(CLINIC_A, OPERATOR_B);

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

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const failedScope = readActiveOperatorScope();
  assert.ok(failedScope);
  vault.set(CLINIC_SQLITE_KEY_STORAGE_KEY, legacyKey);
  files.set(dbA, ENCRYPTED_HEADER);
  const { bindClinicDatabaseOpener } = await import("./clinicDatabaseOpener");
  bindClinicDatabaseOpener(async () => {
    throw new Error("SQLCipher decryption failed");
  });
  await assert.rejects(
    () => clinicDatabaseManager.getOrOpen(CLINIC_A),
    /SQLCipher decryption failed/,
  );
  assert.equal(
    await readClinicSqliteEncryptionBinding(CLINIC_A, OPERATOR_A),
    null,
  );

  await resetRuntime();
  let releasePending: () => void = () => undefined;
  delayPendingWrite = new Promise((resolve) => {
    releasePending = resolve;
  });
  const queueA = queuePendingClinicSqliteDeletes([
    {
      dbName: dbA,
      customerId: CLINIC_A,
      operatorId: OPERATOR_A,
      incarnation: "inc-a",
    },
  ]);
  const queueB = queuePendingClinicSqliteDeletes([
    {
      dbName: dbB,
      customerId: CLINIC_A,
      operatorId: OPERATOR_B,
      incarnation: "inc-b",
    },
  ]);
  releasePending();
  delayPendingWrite = null;
  await Promise.all([queueA, queueB]);
  const pendingFiles = await readPendingClinicSqliteDeletes();
  assert.equal(pendingFiles.length, 2);
  assert.equal(
    pendingFiles.some((entry) => entry.dbName === dbA),
    true,
  );
  assert.equal(
    pendingFiles.some((entry) => entry.dbName === dbB),
    true,
  );

  await Promise.all([
    queuePendingClinicSqliteKeyDelete({
      customerId: CLINIC_A,
      operatorId: OPERATOR_A,
      dbName: dbA,
      incarnation: "inc-a",
    }),
    queuePendingClinicSqliteKeyDelete({
      customerId: CLINIC_A,
      operatorId: OPERATOR_B,
      dbName: dbB,
      incarnation: "inc-b",
    }),
  ]);
  const pendingKeys = await readPendingClinicSqliteKeyDeletes();
  assert.equal(pendingKeys.length, 2);

  await cancelPendingClinicSqliteDeletes(CLINIC_A, OPERATOR_A, dbA);
  const remainingFiles = await readPendingClinicSqliteDeletes();
  assert.equal(remainingFiles.length, 1);
  assert.equal(remainingFiles[0]?.dbName, dbB);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const writeDb = await clinicDatabaseManager.ensureActive(CLINIC_A);
  files.set(dbA, ENCRYPTED_HEADER);
  let releaseWrite: () => void = () => undefined;
  delayWrite = new Promise((resolve) => {
    releaseWrite = resolve;
  });
  const writing = writeDb.write(async () => {
    unsynced = true;
  });
  await new Promise((resolve) => setTimeout(resolve, 20));
  assert.equal(writeStarted, 1);
  assert.equal(writeFinished, 0);
  const deleting = clinicDatabaseManager.deleteClinicData(CLINIC_A);
  await new Promise((resolve) => setTimeout(resolve, 20));
  releaseWrite();
  delayWrite = null;
  await writing;
  await assert.rejects(
    () => deleting,
    /unsynced local changes/,
  );
  assert.equal(writeFinished, 1);
  assert.equal(files.has(dbA), true);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const staleHandle = await clinicDatabaseManager.ensureActive(CLINIC_A);
  files.set(dbA, ENCRYPTED_HEADER);
  unsynced = false;
  let releaseInspect: () => void = () => undefined;
  delayInspect = new Promise((resolve) => {
    releaseInspect = resolve;
  });
  const blockedDelete = clinicDatabaseManager.deleteClinicData(CLINIC_A);
  await new Promise((resolve) => setTimeout(resolve, 20));
  await assert.rejects(
    () =>
      staleHandle.write(async () => {
        unsynced = true;
      }),
    /writes are suspended/,
  );
  releaseInspect();
  delayInspect = null;
  await blockedDelete;
  assert.equal(files.has(dbA), false);

  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  await signIn(OPERATOR_A, "token-a-relogin");
  await clinicDatabaseManager.releaseOpenDatabases();
  let inspected: Database | null = null;
  bindClinicDatabaseOpener(async (dbName) => {
    inspected = fakeDatabase(dbName);
    return inspected;
  });
  files.set(dbA, ENCRYPTED_HEADER);
  unsynced = false;
  let releaseInspectOpen: () => void = () => undefined;
  delayInspect = new Promise((resolve) => {
    releaseInspectOpen = resolve;
  });
  const inspectDelete = clinicDatabaseManager.deleteClinicData(CLINIC_A);
  const inspectDeadline = Date.now() + 2000;
  while (!inspected && Date.now() < inspectDeadline) {
    await new Promise((resolve) => setTimeout(resolve, 10));
  }
  assert.ok(inspected);
  await assert.rejects(
    () =>
      inspected!.write(async () => {
        unsynced = true;
      }),
    /writes are suspended/,
  );
  releaseInspectOpen();
  delayInspect = null;
  await inspectDelete;
  assert.equal(files.has(dbA), false);

  const { bindClinicDatabaseOpener: restoreOpener } = await import(
    "./clinicDatabaseOpener"
  );
  const { bindClinicSqliteFileProbe } = await import(
    "./sqlcipher/clinicSqliteFileProbe"
  );
  restoreOpener(null);
  bindClinicSqliteFileProbe(null);
  console.log("operatorSqlitePhase1Audit: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
