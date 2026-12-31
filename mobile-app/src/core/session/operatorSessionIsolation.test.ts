import assert from "node:assert/strict";
import Module from "node:module";

import type { AuthUser, ProviderSession } from "@/core/security";

const vault = new Map<string, string>();
const fileMemory = new Map<string, string>();

const mod = Module as unknown as {
  _load: (request: string, parent: unknown, isMain: boolean) => unknown;
};
const prevLoad = mod._load;
mod._load = function stubStorageAndSqlite(request, parent, isMain) {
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
  if (request === "expo-file-system") {
    return {
      Paths: { document: { uri: "file:///tmp/" } },
      File: class FakeFile {
        uri: string;
        exists = false;
        constructor(...parts: unknown[]) {
          this.uri = parts.map(String).join("/");
          this.exists = fileMemory.has(this.uri);
        }
        async text(): Promise<string> {
          return fileMemory.get(this.uri) ?? "";
        }
        write(content: string): void {
          fileMemory.set(this.uri, content);
          this.exists = true;
        }
        delete(): void {
          fileMemory.delete(this.uri);
          this.exists = false;
        }
      },
      Directory: class FakeDirectory {
        exists = true;
        create(): void {}
      },
    };
  }
  if (request === "better-sqlite3") {
    return function FakeBetterSqlite() {
      return {};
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
      getInfoAsync: async (uri: string) => ({ exists: fileMemory.has(uri) }),
      readAsStringAsync: async (uri: string) => fileMemory.get(uri) ?? "",
      writeAsStringAsync: async (uri: string, content: string) => {
        fileMemory.set(uri, content);
      },
      deleteAsync: async (uri: string) => {
        fileMemory.delete(uri);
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

function user(
  operatorId: string,
  customerId = CLINIC_A,
  providerId = SHARED_PROVIDER,
): AuthUser {
  return {
    id: providerId,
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
  providerId = SHARED_PROVIDER,
): ProviderSession {
  return {
    token,
    providerId,
    operatorId,
    customerId,
    expiresAt: null,
    absoluteExpiresAt: null,
  };
}

async function signIn(operatorId: string, token: string, customerId = CLINIC_A) {
  const { useAuthStore, useProviderSessionStore } = await import("@/core/security");
  const { persistProviderSession } = await import(
    "../security/vault/persistProviderSession"
  );
  useAuthStore.setState({
    hasHydrated: true,
    customerId,
    user: user(operatorId, customerId),
    accessToken: "device-access",
    logoutInProgress: false,
    offlineAccessGranted: false,
  });
  assert.equal(
    await persistProviderSession(
      session(operatorId, token, customerId),
      useProviderSessionStore.getState().generation,
    ),
    true,
  );
  useProviderSessionStore.getState().setSession(session(operatorId, token, customerId));
}

async function main(): Promise<void> {
  const {
    clinicDbNameForCustomer,
    clinicDbNameForOperator,
    getOrCreateClinicRegistryEntry,
    isLegacyClinicDbName,
    loadClinicRegistry,
    markClinicSynced,
    operatorStoreKey,
    readActiveOperatorScope,
  } = await import("@/core/database");
  const {
    persistPendingProviderRevocation,
    readPendingProviderRevocations,
    readProviderSession,
    readRequestCredentials,
    useAuthStore,
    useProviderSessionStore,
  } = await import("@/core/security");
  const { persistProviderSession } = await import(
    "../security/vault/persistProviderSession"
  );
  const { mapAuthUser } = await import("./mapAuthUser");
  const { mapProviderSession } = await import("./mapProviderSession");
  const { assertCapturedOperatorScope } = await import(
    "../sync/assertCapturedOperatorScope"
  );

  vault.clear();
  useProviderSessionStore.setState({ session: null, logoutInProgress: false });
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC_A,
    user: null,
    accessToken: "device-access",
    sessionEpoch: 3,
  });

  assert.throws(
    () =>
      mapAuthUser({
        id: SHARED_PROVIDER,
        customer_id: CLINIC_A,
        full_name: "Ada",
        email: null,
        currency_symbol: null,
        color: null,
      }),
    /Operator identity is missing or malformed/,
  );
  assert.equal(
    mapProviderSession(
      {
        id: SHARED_PROVIDER,
        customer_id: CLINIC_A,
        full_name: "Ada",
        email: null,
        currency_symbol: null,
        color: null,
        provider_session_token: "token",
      },
      CLINIC_A,
    ),
    null,
  );

  const mapped = mapAuthUser({
    id: SHARED_PROVIDER,
    operator_id: OPERATOR_A,
    customer_id: CLINIC_A,
    full_name: "Ada",
    email: null,
    currency_symbol: null,
    color: null,
  });
  assert.equal(mapped.id, SHARED_PROVIDER);
  assert.equal(mapped.operatorId, OPERATOR_A);

  const nameA = clinicDbNameForOperator(CLINIC_A, OPERATOR_A);
  const nameB = clinicDbNameForOperator(CLINIC_A, OPERATOR_B);
  const nameOtherClinic = clinicDbNameForOperator(CLINIC_B, OPERATOR_A);
  assert.notEqual(nameA, nameB);
  assert.notEqual(nameA, nameOtherClinic);
  assert.equal(isLegacyClinicDbName(clinicDbNameForCustomer(CLINIC_A)), true);
  assert.equal(isLegacyClinicDbName("watermelon"), true);
  assert.equal(isLegacyClinicDbName(nameA), false);

  await getOrCreateClinicRegistryEntry(CLINIC_A);
  const pairing = await loadClinicRegistry();
  assert.equal(pairing.clinics[CLINIC_A]?.dbName, "");
  assert.equal(isLegacyClinicDbName(pairing.clinics[CLINIC_A]?.dbName), false);

  await signIn(OPERATOR_A, "token-a");
  const entryA = await getOrCreateClinicRegistryEntry(CLINIC_A, OPERATOR_A);
  assert.equal(entryA.dbName, nameA);
  await markClinicSynced(CLINIC_A, new Date("2026-01-01T00:00:00.000Z"), "full_clinic", 1, OPERATOR_A);
  await persistPendingProviderRevocation(session(OPERATOR_A, "revoke-a"));

  await signIn(OPERATOR_B, "token-b");
  const entryB = await getOrCreateClinicRegistryEntry(CLINIC_A, OPERATOR_B);
  assert.equal(entryB.dbName, nameB);
  assert.notEqual(entryA.dbName, entryB.dbName);
  const registryAfterB = await loadClinicRegistry();
  assert.equal(
    registryAfterB.clinics[operatorStoreKey(CLINIC_A, OPERATOR_A)!]
      ?.lastSuccessfulSyncAt,
    "2026-01-01T00:00:00.000Z",
  );
  assert.equal(
    registryAfterB.clinics[operatorStoreKey(CLINIC_A, OPERATOR_B)!]
      ?.lastSuccessfulSyncAt,
    null,
  );
  assert.equal((await readProviderSession(CLINIC_A, OPERATOR_A))?.token, "token-a");
  assert.equal((await readProviderSession(CLINIC_A, OPERATOR_B))?.token, "token-b");
  assert.equal(readRequestCredentials().providerSessionToken, "token-b");
  assert.match(readRequestCredentials().scopeKey, new RegExp(OPERATOR_B));

  const pending = await readPendingProviderRevocations();
  assert.equal(pending.some((item) => item.operatorId === OPERATOR_A), true);
  assert.equal(pending.some((item) => item.token === "token-b"), false);

  useAuthStore.setState({ user: user(OPERATOR_A), customerId: CLINIC_A });
  useProviderSessionStore.getState().setSession(session(OPERATOR_B, "token-b"));
  assert.equal(readRequestCredentials().providerSessionToken, null);

  await signIn(OPERATOR_A, "token-a", CLINIC_B);
  await getOrCreateClinicRegistryEntry(CLINIC_B, OPERATOR_A);
  assert.equal(
    (await loadClinicRegistry()).clinics[operatorStoreKey(CLINIC_B, OPERATOR_A)!]
      ?.dbName,
    nameOtherClinic,
  );
  assert.notEqual(
    operatorStoreKey(CLINIC_A, OPERATOR_A),
    operatorStoreKey(CLINIC_B, OPERATOR_A),
  );

  await signIn(OPERATOR_A, "token-a");
  const scopeA = readActiveOperatorScope();
  assert.equal(scopeA?.operatorId, OPERATOR_A);
  await signIn(OPERATOR_B, "token-b");
  const currentScope = readActiveOperatorScope();
  assert.equal(currentScope?.operatorId, OPERATOR_B);
  assert.notEqual(currentScope?.operatorId, OPERATOR_A);
  assert.ok(scopeA);
  assert.throws(
    () => assertCapturedOperatorScope(scopeA),
    /Synchronization scope changed/,
  );
  assert.equal(readRequestCredentials().providerSessionToken, "token-b");
  assert.equal((await readProviderSession(CLINIC_A, OPERATOR_A))?.token, "token-a");

  useProviderSessionStore.getState().clearSession();
  useAuthStore.setState({ user: null, accessToken: "device-access" });
  assert.equal(readRequestCredentials().providerSessionToken, null);
  await signIn(OPERATOR_A, "token-a");
  assert.equal((await readProviderSession(CLINIC_A, OPERATOR_A))?.token, "token-a");
  assert.equal(
    (await loadClinicRegistry()).clinics[operatorStoreKey(CLINIC_A, OPERATOR_A)!]
      ?.lastSuccessfulSyncAt,
    "2026-01-01T00:00:00.000Z",
  );
  assert.equal(
    (await loadClinicRegistry()).clinics[operatorStoreKey(CLINIC_A, OPERATOR_B)!]
      ?.lastSuccessfulSyncAt,
    null,
  );

  const staleGeneration = useProviderSessionStore.getState().generation;
  useProviderSessionStore.getState().clearSession();
  assert.equal(
    await persistProviderSession(session(OPERATOR_A, "stale-a"), staleGeneration),
    false,
  );

  console.log("operatorSessionIsolation: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
