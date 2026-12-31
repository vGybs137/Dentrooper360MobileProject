import assert from "node:assert/strict";
import Module from "node:module";
import { AxiosError, AxiosHeaders, type InternalAxiosRequestConfig } from "axios";

const secureStoreMemory = new Map<string, string>();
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
      getItemAsync: async (key: string) => secureStoreMemory.get(key) ?? null,
      setItemAsync: async (key: string, value: string) => {
        secureStoreMemory.set(key, value);
      },
      deleteItemAsync: async (key: string) => {
        secureStoreMemory.delete(key);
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
      moveAsync: async ({ from, to }: { from: string; to: string }) => {
        const value = fileMemory.get(from);
        if (value !== undefined) {
          fileMemory.set(to, value);
          fileMemory.delete(from);
        }
      },
      makeDirectoryAsync: async () => undefined,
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

async function main(): Promise<void> {
  const { AUTH_ERROR_CODES, httpClient } = await import("@/core/api");
  const { getOrCreateClinicRegistryEntry, markClinicPendingRemoval } =
    await import("@/core/database");
  const {
    AUTH_RECOVER_REGISTRATION_PATH,
    AUTH_REFRESH_PATH,
    clearClinicCredentials,
    CredentialWriteRejectedError,
    persistClinicRefreshToken,
    persistRegistrationRecoveryToken,
    readClinicRefreshToken,
    readRegistrationRecoveryToken,
    useAuthStore,
    useProviderSessionStore,
  } = await import("@/core/security");
  const { refreshSession } = await import("./api/refreshSession");
  const { ensureClinicDeviceSession } = await import("./ensureClinicDeviceSession");
  const { handleStaleSessionWrite } = await import("./handleStaleSessionWrite");

  let responder: (config: InternalAxiosRequestConfig) => Promise<unknown>;
  httpClient.defaults.adapter = async (config) => ({
    data: await responder(config),
    status: 200,
    statusText: "OK",
    headers: {},
    config,
  });

  function wireError(
    config: InternalAxiosRequestConfig,
    status: number,
    code: string,
  ): never {
    throw new AxiosError(
      code,
      "ERR_BAD_REQUEST",
      config,
      {},
      {
        data: { success: false, errors: [{ code, message: code }] },
        status,
        statusText: String(status),
        headers: new AxiosHeaders(),
        config,
      },
    );
  }

  // 1. Add-clinic (mode=add) login activates target clinic device session + 365d recovery
  const epoch = useAuthStore.getState().sessionEpoch;
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC_A,
    accessToken: "access-a",
    refreshToken: "refresh-a",
    expiresAt: new Date(Date.now() + 600_000).toISOString(),
    hasRefreshCredential: true,
  });
  useProviderSessionStore.getState().setSession({
    token: "provider-session-a",
    providerId: "prov-a",
    operatorId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
    customerId: CLINIC_A,
    expiresAt: null,
    absoluteExpiresAt: null,
  });

  await persistClinicRefreshToken(CLINIC_B, "expired-refresh-b", epoch);
  await persistRegistrationRecoveryToken(CLINIC_B, "recovery-b-0", epoch);

  responder = async (config) => {
    if (config.url === AUTH_REFRESH_PATH) {
      return wireError(config, 401, AUTH_ERROR_CODES.refreshTokenExpired);
    }
    if (config.url === AUTH_RECOVER_REGISTRATION_PATH) {
      return {
        success: true,
        data: {
          access_token: "access-b-recovered",
          refresh_token: "refresh-b-recovered",
          expires_at: new Date(Date.now() + 600_000).toISOString(),
          registration_recovery_token: "recovery-b-1",
        },
      };
    }
    throw new Error(`Unexpected URL ${config.url}`);
  };

  await ensureClinicDeviceSession(CLINIC_B);

  assert.equal(useAuthStore.getState().customerId, CLINIC_B);
  assert.equal(useAuthStore.getState().accessToken, "access-b-recovered");
  assert.equal(useProviderSessionStore.getState().session, null);
  assert.equal(await readClinicRefreshToken(CLINIC_A), "refresh-a");
  assert.equal(await readClinicRefreshToken(CLINIC_B), "refresh-b-recovered");
  assert.equal(await readRegistrationRecoveryToken(CLINIC_B), "recovery-b-1");

  // 2. Stale refresh preserves registered clinic vault & rejects removed clinic
  await getOrCreateClinicRegistryEntry(CLINIC_A);
  await getOrCreateClinicRegistryEntry(CLINIC_B);
  const { loadClinicRegistry } = await import("@/core/database");
  const pairingRegistry = await loadClinicRegistry();
  assert.equal(pairingRegistry.clinics[CLINIC_A]?.dbName, "");
  assert.equal(pairingRegistry.clinics[CLINIC_B]?.dbName, "");
  await markClinicPendingRemoval(CLINIC_B);

  await assert.rejects(
    handleStaleSessionWrite(
      {
        accessToken: "rotated-access-a",
        refreshToken: "rotated-refresh-a",
        expiresAt: new Date(Date.now() + 600_000),
        user: null,
      },
      CLINIC_A,
      epoch,
    ),
    (err: unknown) =>
      err instanceof CredentialWriteRejectedError && err.refreshToken === null,
  );
  assert.equal(await readClinicRefreshToken(CLINIC_A), "rotated-refresh-a");
  assert.equal(useAuthStore.getState().accessToken, "access-b-recovered");
  assert.equal(useAuthStore.getState().refreshToken !== "rotated-refresh-a", true);

  await assert.rejects(
    handleStaleSessionWrite(
      {
        accessToken: "orphan-access",
        refreshToken: "orphan-refresh",
        expiresAt: new Date(Date.now() + 600_000),
        user: null,
      },
      CLINIC_B,
      epoch,
    ),
    (err: unknown) =>
      err instanceof CredentialWriteRejectedError &&
      err.refreshToken === "orphan-refresh",
  );

  // 3. Stale terminal refresh clears only stale clinic vault without wiping active clinic
  responder = async (config) =>
    wireError(config, 401, AUTH_ERROR_CODES.sessionRevoked);

  await assert.rejects(
    refreshSession({
      refreshToken: "dead-refresh-a",
      capturedCustomerId: CLINIC_A,
    }),
    (err: unknown) => err instanceof CredentialWriteRejectedError,
  );

  assert.equal(await readClinicRefreshToken(CLINIC_A), null);
  assert.equal(useAuthStore.getState().customerId, CLINIC_B);
  assert.equal(useAuthStore.getState().accessToken, "access-b-recovered");

  await clearClinicCredentials(CLINIC_A);
  await clearClinicCredentials(CLINIC_B);
  console.log("phase5SessionIsolation: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
