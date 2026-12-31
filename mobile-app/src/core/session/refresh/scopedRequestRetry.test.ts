import assert from "node:assert/strict";

import {
  AxiosError,
  AxiosHeaders,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from "axios";

import {
  apiAuthBinding,
  apiMessagesBinding,
  AUTH_ERROR_CODES,
  httpClient,
  PROVIDER_SESSION_HEADER,
  ApiError,
} from "@/core/api";
import {
  forgetProviderSession,
  readRequestCredentials,
  useAuthStore,
  useProviderSessionStore,
} from "@/core/security";

import { runScopedRefresh } from "./runScopedRefresh";

type Sent = { url: string; bearer: string | null; provider: string | null };

const sent: Sent[] = [];
let respond: (config: InternalAxiosRequestConfig) => Promise<AxiosResponse>;
let recycleCount = 0;
let rejections: string[] = [];
let recyclePromise: Promise<void> | null = null;

function ok(config: InternalAxiosRequestConfig): AxiosResponse {
  return {
    data: { success: true, data: { url: config.url } },
    status: 200,
    statusText: "OK",
    headers: {},
    config,
  };
}

function fail(config: InternalAxiosRequestConfig, status: number, code?: string): never {
  const response: AxiosResponse = {
    data: {
      success: false,
      errors: code ? [{ code, message: code }] : [],
    },
    status,
    statusText: "error",
    headers: {},
    config,
  };
  throw new AxiosError(code ?? "error", "ERR_BAD_REQUEST", config, null, response);
}

function header(config: InternalAxiosRequestConfig, name: string): string | null {
  const value = AxiosHeaders.from(config.headers).get(name);
  return typeof value === "string" ? value : null;
}

httpClient.defaults.adapter = async (config) => {
  const bearer = header(config, "Authorization");
  sent.push({
    url: config.url ?? "",
    bearer: bearer ? bearer.replace(/^Bearer /, "") : null,
    provider: header(config, PROVIDER_SESSION_HEADER),
  });
  return respond(config);
};

apiMessagesBinding.bind({
  requestFailed: () => "Request failed",
  unableToReachServer: () => "Unable to reach server",
});

function recycle(): Promise<void> {
  if (!recyclePromise) {
    recyclePromise = (async () => {
      recycleCount += 1;
      await new Promise((resolve) => setTimeout(resolve, 5));
      useAuthStore.getState().setAccessToken(`access-${recycleCount + 1}`);
    })().finally(() => {
      recyclePromise = null;
    });
  }
  return recyclePromise;
}

apiAuthBinding.bind({
  getRequestCredentials: async () => readRequestCredentials(),
  refreshForScope: (scopeKey, sentAccessToken) =>
    runScopedRefresh(
      {
        readScopeKey: () => readRequestCredentials().scopeKey,
        readAccessToken: () => useAuthStore.getState().accessToken,
        hasMemoryRefreshToken: () => Boolean(useAuthStore.getState().refreshToken),
        recycle,
        restore: async () => null,
      },
      scopeKey,
      sentAccessToken,
    ),
  rejectProviderSession: async (scopeKey, code) => {
    if (readRequestCredentials().scopeKey !== scopeKey) {
      return;
    }
    rejections.push(code);
    await forgetProviderSession(useAuthStore.getState().customerId);
  },
});

function signIn(): void {
  useAuthStore.setState({
    customerId: "clinic-a",
    user: {
      id: "provider-1",
      operatorId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
      customerId: "clinic-a",
    } as never,
    accessToken: "access-1",
    refreshToken: "refresh-1",
    hasRefreshCredential: true,
    logoutInProgress: false,
  });
  useProviderSessionStore.setState({ logoutInProgress: false });
  useProviderSessionStore.getState().setSession({
    token: "provider-token-1",
    providerId: "provider-1",
    operatorId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
    customerId: "clinic-a",
    expiresAt: null,
    absoluteExpiresAt: null,
  });
  sent.length = 0;
  recycleCount = 0;
  rejections = [];
}

async function expectApiError(promise: Promise<unknown>, status: number): Promise<ApiError> {
  try {
    await promise;
  } catch (error) {
    assert.ok(error instanceof ApiError, `expected ApiError, got ${String(error)}`);
    assert.equal(error.status, status);
    return error;
  }
  assert.fail("request should have failed");
}

async function testDeviceRefreshRetriesOnce(): Promise<void> {
  signIn();
  respond = async (config) => {
    if (header(config, "Authorization") === "Bearer access-1") {
      fail(config, 401, AUTH_ERROR_CODES.accessTokenExpired);
    }
    return ok(config);
  };

  await httpClient.post("/sync/pull", {}, { withProviderSession: true });
  assert.equal(recycleCount, 1);
  assert.deepEqual(
    sent.map((entry) => entry.bearer),
    ["access-1", "access-2"],
  );
  assert.deepEqual(
    sent.map((entry) => entry.provider),
    ["provider-token-1", "provider-token-1"],
  );

  // A second expiry on the retried request is returned, never retried again.
  signIn();
  respond = async (config) => fail(config, 401, AUTH_ERROR_CODES.accessTokenExpired);
  await expectApiError(httpClient.get("/clinical"), 401);
  assert.equal(recycleCount, 1);
  assert.equal(sent.length, 2);
}

async function testConcurrentRefreshRotatesOnce(): Promise<void> {
  signIn();
  respond = async (config) => {
    if (header(config, "Authorization") === "Bearer access-1") {
      fail(config, 401, AUTH_ERROR_CODES.accessTokenExpired);
    }
    return ok(config);
  };

  await Promise.all([
    httpClient.get("/a"),
    httpClient.get("/b"),
    httpClient.get("/c"),
  ]);
  assert.equal(recycleCount, 1);
  assert.equal(sent.filter((entry) => entry.bearer === "access-2").length, 3);

  // A request that fails with a token already replaced retries without rotating again.
  respond = async (config) => {
    if (config.url === "/late" && header(config, "Authorization") === "Bearer access-2") {
      useAuthStore.getState().setAccessToken("access-3");
      fail(config, 401, AUTH_ERROR_CODES.accessTokenExpired);
    }
    return ok(config);
  };
  await httpClient.get("/late");
  assert.equal(recycleCount, 1);
  assert.equal(sent.at(-1)?.bearer, "access-3");
}

async function testProviderExpirationDoesNotRefresh(): Promise<void> {
  signIn();
  respond = async (config) => fail(config, 401, AUTH_ERROR_CODES.providerSessionExpired);

  await expectApiError(httpClient.get("/me", { withProviderSession: true }), 401);
  assert.equal(recycleCount, 0);
  assert.deepEqual(rejections, [AUTH_ERROR_CODES.providerSessionExpired]);
  assert.equal(useProviderSessionStore.getState().session, null);
  assert.equal(useAuthStore.getState().user, null);
  // Device credentials stay: the next step is a password login, not pairing.
  assert.equal(useAuthStore.getState().accessToken, "access-1");
  assert.equal(useAuthStore.getState().refreshToken, "refresh-1");
  assert.equal(useAuthStore.getState().customerId, "clinic-a");
}

async function testNetworkFailureDoesNotRefreshOrSignOut(): Promise<void> {
  signIn();
  respond = async (config) => {
    throw new AxiosError("Network Error", "ERR_NETWORK", config, null, undefined);
  };

  await expectApiError(httpClient.get("/sync", { withProviderSession: true }), 0);
  assert.equal(recycleCount, 0);
  assert.deepEqual(rejections, []);
  assert.ok(useProviderSessionStore.getState().session);
  assert.ok(useAuthStore.getState().user);
}

async function testUncodedAndRevokedFailuresAreNotRetried(): Promise<void> {
  for (const [status, code] of [
    [401, undefined],
    [401, AUTH_ERROR_CODES.sessionRevoked],
    [403, AUTH_ERROR_CODES.deviceLocked],
    [401, AUTH_ERROR_CODES.invalidAccessToken],
  ] as const) {
    signIn();
    respond = async (config) => fail(config, status, code);
    await expectApiError(httpClient.get("/x"), status);
    assert.equal(recycleCount, 0, `no refresh for ${status} ${code ?? "uncoded"}`);
    assert.equal(sent.length, 1);
  }
}

async function testStaleScopeAfterClinicSwitchIsNotRetried(): Promise<void> {
  signIn();
  respond = async (config) => {
    // The clinic switches while the request is in flight.
    useAuthStore.getState().setCustomerId("clinic-b");
    useAuthStore.getState().setAccessToken("access-b");
    fail(config, 401, AUTH_ERROR_CODES.accessTokenExpired);
  };

  await expectApiError(httpClient.get("/clinical", { withProviderSession: true }), 401);
  assert.equal(recycleCount, 0);
  assert.equal(sent.length, 1);

  // A provider rejection from the old clinic cannot sign out the new one.
  signIn();
  useAuthStore.getState().setCustomerId("clinic-a");
  respond = async (config) => {
    useProviderSessionStore.getState().setSession({
      token: "provider-token-2",
      providerId: "provider-1",
      operatorId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
      customerId: "clinic-a",
      expiresAt: null,
      absoluteExpiresAt: null,
    });
    fail(config, 401, AUTH_ERROR_CODES.providerSessionRevoked);
  };
  await expectApiError(httpClient.get("/me", { withProviderSession: true }), 401);
  assert.deepEqual(rejections, []);
  assert.equal(useProviderSessionStore.getState().session?.token, "provider-token-2");

  // An operator switch on the same clinic must not retry the previous operator request.
  signIn();
  respond = async (config) => {
    useAuthStore.setState({
      user: {
        id: "provider-1",
        operatorId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
        customerId: "clinic-a",
      } as never,
    });
    useProviderSessionStore.getState().setSession({
      token: "provider-token-b",
      providerId: "provider-1",
      operatorId: "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb",
      customerId: "clinic-a",
      expiresAt: null,
      absoluteExpiresAt: null,
    });
    fail(config, 401, AUTH_ERROR_CODES.accessTokenExpired);
  };
  await expectApiError(httpClient.get("/clinical", { withProviderSession: true }), 401);
  assert.equal(recycleCount, 0);
  assert.equal(useProviderSessionStore.getState().session?.token, "provider-token-b");
}

async function testProviderHeaderIsOptInAndClinicBound(): Promise<void> {
  signIn();
  respond = async (config) => ok(config);

  await httpClient.get("/auth/clinics");
  assert.equal(sent.at(-1)?.provider, null);

  await httpClient.get("/sync", { withProviderSession: true });
  assert.equal(sent.at(-1)?.provider, "provider-token-1");

  useAuthStore.getState().setCustomerId("clinic-b");
  await httpClient.get("/sync", { withProviderSession: true });
  assert.equal(sent.at(-1)?.provider, null);

  signIn();
  useProviderSessionStore.getState().beginLogout();
  await httpClient.get("/sync", { withProviderSession: true });
  assert.equal(sent.at(-1)?.provider, null);
  useProviderSessionStore.getState().endLogout();
}

async function main(): Promise<void> {
  useAuthStore.setState({ hasHydrated: true });
  await testDeviceRefreshRetriesOnce();
  await testConcurrentRefreshRotatesOnce();
  await testProviderExpirationDoesNotRefresh();
  await testNetworkFailureDoesNotRefreshOrSignOut();
  await testUncodedAndRevokedFailuresAreNotRetried();
  await testStaleScopeAfterClinicSwitchIsNotRetried();
  await testProviderHeaderIsOptInAndClinicBound();
  console.log("scopedRequestRetry: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
