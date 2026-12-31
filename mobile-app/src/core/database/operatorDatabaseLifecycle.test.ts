import assert from "node:assert/strict";
import Module from "node:module";

import type { Database } from "@nozbe/watermelondb";

import type { AuthUser, ProviderSession } from "@/core/security";

const vault = new Map<string, string>();
const openedDbNames: string[] = [];
let delayOpen: Promise<void> | null = null;
let unsynced = false;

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
      deleteAsync: async () => undefined,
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

function user(
  operatorId: string,
  customerId = CLINIC_A,
): AuthUser {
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
  const { useAuthStore, useProviderSessionStore } = await import("@/core/security");
  delayOpen = null;
  unsynced = false;
  openedDbNames.length = 0;
  vault.clear();
  bindClinicDatabaseOpener(async (dbName) => {
    openedDbNames.push(dbName);
    if (delayOpen) {
      await delayOpen;
    }
    return fakeDatabase(dbName);
  });
  const { bindClinicSqliteFileProbe } = await import(
    "./sqlcipher/clinicSqliteFileProbe"
  );
  bindClinicSqliteFileProbe({
    readHeader: () => null,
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
  const {
    clinicDatabaseManager,
  } = await import("./ClinicDatabaseManager");
  const { clinicDbNameForOperator } = await import("./clinicDbNames");
  const {
    getOrCreateClinicRegistryEntry,
    loadClinicRegistry,
    markClinicSynced,
    operatorStoreKey,
    readActiveOperatorScope,
  } = await import("./index");
  const { lookupClinicRegistryEntry } = await import(
    "./registry/lookupClinicRegistryEntry"
  );
  const { demoteOperatorClinicDatabase } = await import(
    "./demoteOperatorClinicDatabase"
  );
  const { isProviderSessionBound } = await import(
    "../security/session/isProviderSessionBound"
  );
  const { assertCapturedOperatorScope } = await import(
    "../sync/assertCapturedOperatorScope"
  );
  const { useAuthStore, useProviderSessionStore, readRequestCredentials } =
    await import("@/core/security");

  await resetRuntime();

  // Pairing-only registry access never claims a clinical operator row.
  await getOrCreateClinicRegistryEntry(CLINIC_A);
  const pairing = await lookupClinicRegistryEntry(CLINIC_A, null);
  assert.equal(pairing?.dbName, "");
  assert.equal(pairing?.operatorId, null);
  assert.equal(await lookupClinicRegistryEntry(CLINIC_A, OPERATOR_A), null);

  await signIn(OPERATOR_A, "token-a");
  const openedA = await clinicDatabaseManager.ensureActive(CLINIC_A);
  assert.equal((openedA as unknown as { dbName: string }).dbName, clinicDbNameForOperator(CLINIC_A, OPERATOR_A));
  assert.equal(clinicDatabaseManager.tryGetActive(), openedA);
  assert.equal(clinicDatabaseManager.requireActive(), openedA);

  // Stale active access after logout.
  const scopeBeforeLogout = readActiveOperatorScope();
  assert.ok(scopeBeforeLogout);
  useProviderSessionStore.getState().beginLogout();
  clinicDatabaseManager.sealActiveAccess();
  assert.equal(clinicDatabaseManager.tryGetActive(), null);
  assert.throws(() => clinicDatabaseManager.requireActive(), /not ready/);
  assert.equal(readRequestCredentials().providerSessionToken, null);
  useProviderSessionStore.getState().endLogout();

  // Operator A switching to Operator B during database opening.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  let releaseOpen: () => void = () => undefined;
  delayOpen = new Promise<void>((resolve) => {
    releaseOpen = resolve;
  });
  const openingA = clinicDatabaseManager.ensureActive(CLINIC_A);
  await signIn(OPERATOR_B, "token-b");
  releaseOpen();
  await assert.rejects(openingA, /discarded after the operator session changed|signed-in operator/);
  delayOpen = null;
  const openedB = await clinicDatabaseManager.ensureActive(CLINIC_A);
  assert.equal(
    (openedB as unknown as { dbName: string }).dbName,
    clinicDbNameForOperator(CLINIC_A, OPERATOR_B),
  );
  assert.equal(clinicDatabaseManager.tryGetActive(), openedB);
  assert.notEqual(
    clinicDbNameForOperator(CLINIC_A, OPERATOR_A),
    clinicDbNameForOperator(CLINIC_A, OPERATOR_B),
  );

  // Same operator re-login during a captured synchronization scope.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  const capturedSync = readActiveOperatorScope();
  assert.ok(capturedSync);
  useProviderSessionStore.getState().beginLogout();
  clinicDatabaseManager.sealActiveAccess();
  useProviderSessionStore.getState().endLogout();
  await signIn(OPERATOR_A, "token-a-again");
  assert.throws(
    () => assertCapturedOperatorScope(capturedSync),
    /Synchronization scope changed/,
  );
  const recaptured = readActiveOperatorScope();
  assert.equal(recaptured?.operatorId, OPERATOR_A);
  assert.notEqual(recaptured?.generation, capturedSync.generation);

  // Old-session callback cannot publish into a new session.
  const staleCallbackScope = capturedSync;
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  assert.equal(clinicDatabaseManager.getActiveOperatorId(), OPERATOR_A);
  assert.throws(
    () => assertCapturedOperatorScope(staleCallbackScope),
    /Synchronization scope changed/,
  );

  // Concurrent opening and closing.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  let releaseConcurrent: () => void = () => undefined;
  delayOpen = new Promise<void>((resolve) => {
    releaseConcurrent = resolve;
  });
  const concurrentOpen = clinicDatabaseManager.getOrOpen(CLINIC_A);
  const concurrentClose = clinicDatabaseManager.releaseOpenDatabases();
  releaseConcurrent();
  await Promise.allSettled([concurrentOpen, concurrentClose]);
  delayOpen = null;
  assert.equal(clinicDatabaseManager.tryGetActive(), null);

  // Immediate offline logout sealing withholds the handle before any network wait.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const live = await clinicDatabaseManager.ensureActive(CLINIC_A);
  assert.equal(clinicDatabaseManager.tryGetActive(), live);
  useProviderSessionStore.getState().beginLogout();
  clinicDatabaseManager.sealActiveAccess();
  assert.equal(clinicDatabaseManager.tryGetActive(), null);
  assert.throws(() => clinicDatabaseManager.requireActive(), /not ready/);
  useProviderSessionStore.getState().endLogout();

  // Missing or mismatched operator identity.
  assert.equal(
    isProviderSessionBound(session(OPERATOR_A, "token-a"), {
      customerId: CLINIC_A,
      providerId: SHARED_PROVIDER,
      operatorId: null,
    }),
    false,
  );
  assert.equal(
    isProviderSessionBound(session(OPERATOR_A, "token-a"), {
      customerId: CLINIC_A,
      providerId: SHARED_PROVIDER,
      operatorId: OPERATOR_B,
    }),
    false,
  );
  useAuthStore.setState({ user: { ...user(OPERATOR_A), operatorId: "" } });
  assert.equal(readActiveOperatorScope(), null);

  // Registry updates involving different customers and operators.
  await resetRuntime();
  await getOrCreateClinicRegistryEntry(CLINIC_A);
  await signIn(OPERATOR_A, "token-a");
  await getOrCreateClinicRegistryEntry(CLINIC_A, OPERATOR_A);
  await markClinicSynced(
    CLINIC_A,
    new Date("2026-01-01T00:00:00.000Z"),
    "full_clinic",
    1,
    OPERATOR_A,
  );
  await Promise.all([
    getOrCreateClinicRegistryEntry(CLINIC_A, OPERATOR_B),
    getOrCreateClinicRegistryEntry(CLINIC_B, OPERATOR_A),
  ]);
  const registry = await loadClinicRegistry();
  assert.equal(
    registry.clinics[operatorStoreKey(CLINIC_A, OPERATOR_A)!]?.lastSuccessfulSyncAt,
    "2026-01-01T00:00:00.000Z",
  );
  assert.equal(
    registry.clinics[operatorStoreKey(CLINIC_A, OPERATOR_B)!]?.lastSuccessfulSyncAt,
    null,
  );
  assert.equal(
    registry.clinics[operatorStoreKey(CLINIC_B, OPERATOR_A)!]?.dbName,
    clinicDbNameForOperator(CLINIC_B, OPERATOR_A),
  );
  assert.equal(registry.clinics[CLINIC_A]?.dbName, "");

  // Safe warm-budget demotion never opens or drains a foreign-operator store.
  await signIn(OPERATOR_A, "token-a");
  const openedBeforeDemote = openedDbNames.length;
  const foreignStoreKey = operatorStoreKey(CLINIC_A, OPERATOR_B);
  assert.ok(foreignStoreKey);
  const demoteResult = await demoteOperatorClinicDatabase(
    {
      activeStoreKey: operatorStoreKey(CLINIC_A, OPERATOR_A),
      openDatabases: new Map([
        [
          foreignStoreKey,
          {
            database: fakeDatabase(
              clinicDbNameForOperator(CLINIC_A, OPERATOR_B),
            ),
            scope: {
              customerId: CLINIC_A,
              operatorId: OPERATOR_B,
              storeKey: foreignStoreKey,
              sessionEpoch: 1,
              generation: 1,
              scopeKey: "foreign",
            },
          },
        ],
      ]),
      drainBeforeDemote: async () => {
        throw new Error("drain must not run for a sealed foreign store");
      },
      closeOpenHandle: async () => {
        throw new Error("must not close another operator's store");
      },
      readActiveStoreKey: () => operatorStoreKey(CLINIC_A, OPERATOR_A),
    },
    CLINIC_A,
    OPERATOR_B,
  );
  assert.equal(demoteResult, "not_warm");
  assert.equal(openedDbNames.length, openedBeforeDemote);

  // Preservation of sealed pending work: B cannot inherit A's checkpoint.
  await signIn(OPERATOR_B, "token-b");
  assert.equal(
    (await loadClinicRegistry()).clinics[operatorStoreKey(CLINIC_A, OPERATOR_A)!]
      ?.lastSuccessfulSyncAt,
    "2026-01-01T00:00:00.000Z",
  );
  assert.equal(
    (await lookupClinicRegistryEntry(CLINIC_A, OPERATOR_B))?.lastSuccessfulSyncAt,
    null,
  );

  // REV-509: a stale captured scope must not seal a newer session's handle.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  const staleScope = readActiveOperatorScope();
  assert.ok(staleScope);
  await signIn(OPERATOR_B, "token-b");
  const liveBHandle = await clinicDatabaseManager.ensureActive(CLINIC_A);
  clinicDatabaseManager.sealCapturedActiveAccess(staleScope);
  assert.equal(clinicDatabaseManager.tryGetActive(), liveBHandle);

  // REV-510: a missing handle is not treated as a clean store.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  await signIn(OPERATOR_B, "token-b");
  await signIn(OPERATOR_A, "token-a-again");
  await clinicDatabaseManager.releaseOpenDatabases();
  unsynced = true;
  await assert.rejects(
    () => clinicDatabaseManager.deleteClinicData(CLINIC_A),
    /unsynced local changes|pending-work status/,
  );

  // REV-511: demotion after a session change does not close or delete.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await clinicDatabaseManager.ensureActive(CLINIC_A);
  const capturedDemote = readActiveOperatorScope();
  assert.ok(capturedDemote);
  await signIn(OPERATOR_B, "token-b");
  const demoteAfterSwitch = await clinicDatabaseManager.demoteClinic(
    CLINIC_A,
    OPERATOR_A,
  );
  assert.equal(demoteAfterSwitch, "not_warm");

  // REV-512: the logout barrier seals access before any storage wait.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  const beforeBarrier = await clinicDatabaseManager.ensureActive(CLINIC_A);
  assert.equal(clinicDatabaseManager.tryGetActive(), beforeBarrier);
  const { beginClinicalLogoutBarrier } = await import(
    "../session/beginClinicalLogoutBarrier"
  );
  beginClinicalLogoutBarrier();
  assert.equal(clinicDatabaseManager.tryGetActive(), null);
  useProviderSessionStore.getState().endLogout();

  // REV-513: a registry filename that does not match the operator identity is refused.
  await resetRuntime();
  await signIn(OPERATOR_A, "token-a");
  await getOrCreateClinicRegistryEntry(CLINIC_A, OPERATOR_A);
  const { mutateClinicRegistry } = await import("./registry/mutateClinicRegistry");
  await mutateClinicRegistry((state) => {
    const key = operatorStoreKey(CLINIC_A, OPERATOR_A);
    if (key && state.clinics[key]) {
      state.clinics[key] = {
        ...state.clinics[key],
        dbName: "clinic_mismatched",
      };
    }
    return state.clinics[key!];
  });
  await assert.rejects(
    () => clinicDatabaseManager.ensureActive(CLINIC_A),
    /not bound to the signed-in operator/,
  );

  const { bindClinicDatabaseOpener } = await import("./clinicDatabaseOpener");
  bindClinicDatabaseOpener(null);
  const { bindClinicSqliteFileProbe } = await import(
    "./sqlcipher/clinicSqliteFileProbe"
  );
  bindClinicSqliteFileProbe(null);
  console.log("operatorDatabaseLifecycle: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
