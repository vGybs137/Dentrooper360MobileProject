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
  const { httpClient, PROVIDER_SESSION_HEADER } = await import("@/core/api");
  const { getOrCreateClinicRegistryEntry } = await import("@/core/database");
  const {
    AUTH_LOGOUT_PATH,
    CredentialWriteRejectedError,
    persistPendingProviderRevocation,
    readClinicRefreshToken,
    readPendingProviderRevocations,
    readProviderSession,
    readRequestCredentials,
    useAuthStore,
    useProviderSessionStore,
  } = await import("@/core/security");
  const { persistSession } = await import("./persistSession");
  const { completeProviderLogout } = await import("./completeProviderLogout");
  const { retryPendingProviderRevocations } = await import(
    "./retryPendingProviderRevocations"
  );

  let logoutShouldFail = false;
  const logoutCalls: { provider: string | null }[] = [];
  httpClient.defaults.adapter = async (config: InternalAxiosRequestConfig) => {
    if (config.url === AUTH_LOGOUT_PATH) {
      logoutCalls.push({
        provider:
          (config.headers[PROVIDER_SESSION_HEADER] as string | undefined) ?? null,
      });
      if (logoutShouldFail) {
        throw new AxiosError(
          "offline",
          "ERR_NETWORK",
          config,
          {},
          undefined,
        );
      }
      return {
        data: "",
        status: 204,
        statusText: "No Content",
        headers: {},
        config,
      };
    }
    throw new AxiosError("unexpected", "ERR_BAD_REQUEST", config, {}, {
      data: {},
      status: 500,
      statusText: "500",
      headers: new AxiosHeaders(),
      config,
    });
  };

  await getOrCreateClinicRegistryEntry(CLINIC_A);
  await getOrCreateClinicRegistryEntry(CLINIC_B);

  const epoch = useAuthStore.getState().sessionEpoch;
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC_B,
    accessToken: "access-b",
    refreshToken: "refresh-b",
    expiresAt: new Date(Date.now() + 600_000).toISOString(),
    hasRefreshCredential: true,
    logoutInProgress: false,
    sessionEpoch: epoch,
    user: {
      id: "provider-b",
      operatorId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
      customerId: CLINIC_B,
    } as never,
  });
  useProviderSessionStore.getState().setSession({
    token: "provider-b",
    providerId: "provider-b",
    operatorId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
    customerId: CLINIC_B,
    expiresAt: null,
    absoluteExpiresAt: null,
  });

  await assert.rejects(
    persistSession(
      {
        accessToken: "rotated-access-a",
        refreshToken: "rotated-refresh-a",
        expiresAt: new Date(Date.now() + 600_000),
        user: {
          id: "provider-a",
          operatorId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
          customerId: CLINIC_A,
        } as never,
      },
      CLINIC_A,
      { capturedCustomerId: CLINIC_A, capturedEpoch: epoch },
    ),
    (err: unknown) =>
      err instanceof CredentialWriteRejectedError && err.refreshToken === null,
  );
  assert.equal(await readClinicRefreshToken(CLINIC_A), "rotated-refresh-a");
  assert.equal(useAuthStore.getState().customerId, CLINIC_B);
  assert.equal(useAuthStore.getState().accessToken, "access-b");
  assert.equal(useAuthStore.getState().refreshToken, "refresh-b");

  useAuthStore.setState({ sessionEpoch: epoch + 1, customerId: CLINIC_B });
  await assert.rejects(
    persistSession(
      {
        accessToken: "rotated-access-a-2",
        refreshToken: "rotated-refresh-a-2",
        expiresAt: new Date(Date.now() + 600_000),
        user: null,
      },
      CLINIC_A,
      { capturedCustomerId: CLINIC_A, capturedEpoch: epoch },
    ),
    (err: unknown) =>
      err instanceof CredentialWriteRejectedError && err.refreshToken === null,
  );
  assert.equal(await readClinicRefreshToken(CLINIC_A), "rotated-refresh-a-2");
  assert.equal(useAuthStore.getState().refreshToken, "refresh-b");

  logoutShouldFail = true;
  logoutCalls.length = 0;
  useAuthStore.setState({
    customerId: CLINIC_B,
    sessionEpoch: epoch + 1,
    user: {
      id: "provider-b",
      operatorId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
      customerId: CLINIC_B,
    } as never,
  });
  useProviderSessionStore.getState().setSession({
    token: "provider-logout-token",
    providerId: "provider-b",
    operatorId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
    customerId: CLINIC_B,
    expiresAt: null,
    absoluteExpiresAt: null,
  });
  await persistPendingProviderRevocation({
    token: "should-not-send",
    providerId: "other",
    operatorId: "cccccccc-cccc-4ccc-8ccc-cccccccccccc",
    customerId: CLINIC_A,
  });

  await completeProviderLogout();
  assert.equal(useProviderSessionStore.getState().session, null);
  assert.equal(await readProviderSession(CLINIC_B), null);
  assert.equal(readRequestCredentials().providerSessionToken, null);
  const pendingAfterOffline = await readPendingProviderRevocations();
  assert.equal(
    pendingAfterOffline.some((item) => item.token === "provider-logout-token"),
    true,
  );
  assert.equal(
    pendingAfterOffline.some((item) => item.token === "should-not-send"),
    true,
  );

  logoutShouldFail = false;
  logoutCalls.length = 0;
  await retryPendingProviderRevocations();
  assert.equal(
    logoutCalls.some((call) => call.provider === "provider-logout-token"),
    true,
  );
  assert.equal((await readPendingProviderRevocations()).length, 0);
  assert.equal(readRequestCredentials().providerSessionToken, null);
  assert.equal(useAuthStore.getState().refreshToken, "refresh-b");

  console.log("finalAcceptanceHardening: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
