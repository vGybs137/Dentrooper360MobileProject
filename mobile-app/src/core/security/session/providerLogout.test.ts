import assert from "node:assert/strict";
import { createRequire } from "node:module";

import type { AxiosResponse } from "axios";

import { httpClient, PROVIDER_SESSION_HEADER } from "@/core/api";

import { isSessionAuthenticated } from "../gates/isSessionAuthenticated";
import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import type { AuthUser, ProviderSession } from "../types";
import { persistProviderSession } from "../vault/persistProviderSession";
import { readProviderSession } from "../vault/readProviderSession";

import { establishProviderSession } from "./establishProviderSession";
import { forgetProviderSession } from "./forgetProviderSession";
import { readRequestCredentials } from "./readRequestCredentials";
import { resumePendingLogout } from "./resumePendingLogout";
import { revokeProviderSessionBestEffort } from "./revokeProviderSessionBestEffort";
import { runProviderLogout, type ProviderLogoutSteps } from "./runProviderLogout";

type SecureStoreStub = {
  getItemAsync: (key: string) => Promise<string | null>;
  setItemAsync: (key: string, value: string) => Promise<void>;
  deleteItemAsync: (key: string) => Promise<void>;
};

const vault = new Map<string, string>();
const secureStore = createRequire(__filename)("expo-secure-store") as SecureStoreStub;
secureStore.getItemAsync = async (key) => vault.get(key) ?? null;
secureStore.setItemAsync = async (key, value) => {
  vault.set(key, value);
};
secureStore.deleteItemAsync = async (key) => {
  vault.delete(key);
};

type LogoutCall = { body: unknown; provider: string | null; bearer: string | null };
const logoutCalls: LogoutCall[] = [];
httpClient.defaults.adapter = async (config) => {
  logoutCalls.push({
    body: typeof config.data === "string" ? JSON.parse(config.data) : config.data,
    provider: (config.headers[PROVIDER_SESSION_HEADER] as string | undefined) ?? null,
    bearer: (config.headers.Authorization as string | undefined) ?? null,
  });
  const response: AxiosResponse = {
    data: "",
    status: 204,
    statusText: "No Content",
    headers: {},
    config,
  };
  return response;
};

const CLINIC = "clinic-a";
const DEVICE_KEYS = {
  active: "auth.refreshToken.v1",
  clinic: `auth.refreshToken.clinic.v1.${CLINIC}`,
  recovery: `auth.registrationRecovery.v1.${CLINIC}`,
};

const OPERATOR_1 = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
const OPERATOR_2 = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";

function provider(id: string, token: string): { user: AuthUser; session: ProviderSession } {
  const operatorId = id === "provider-2" ? OPERATOR_2 : OPERATOR_1;
  return {
    user: { id, operatorId, customerId: CLINIC } as AuthUser,
    session: {
      token,
      providerId: id,
      operatorId,
      customerId: CLINIC,
      expiresAt: null,
      absoluteExpiresAt: null,
    },
  };
}

async function pairedDeviceWithProvider(): Promise<void> {
  vault.clear();
  logoutCalls.length = 0;
  vault.set(DEVICE_KEYS.active, "device-refresh");
  vault.set(DEVICE_KEYS.clinic, "device-refresh");
  vault.set(DEVICE_KEYS.recovery, "recovery-token");
  useProviderSessionStore.setState({ session: null, logoutInProgress: false });
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC,
    user: null,
    accessToken: "device-access",
    refreshToken: "device-refresh",
    hasRefreshCredential: true,
    logoutInProgress: false,
    offlineAccessGranted: false,
  });

  const signedIn = provider("provider-1", "provider-token-1");
  await establishProviderSession(
    signedIn.user,
    signedIn.session,
    useProviderSessionStore.getState().generation,
  );
}

function logoutSteps(overrides: Partial<ProviderLogoutSteps> = {}): {
  steps: ProviderLogoutSteps;
  order: string[];
} {
  const order: string[] = [];
  const token = useProviderSessionStore.getState().session?.token;
  const steps: ProviderLogoutSteps = {
    markPending: async () => {
      order.push("mark");
    },
    stopSync: () => {
      order.push("stopSync");
    },
    finalSync: async () => {
      order.push("finalSync");
    },
    begin: () => {
      order.push("begin");
      useProviderSessionStore.getState().beginLogout();
    },
    waitForSyncIdle: async () => {
      order.push("waitIdle");
    },
    revoke: async () => {
      order.push("revoke");
      await revokeProviderSessionBestEffort(token);
    },
    clearLocal: async () => {
      order.push("clearLocal");
      await forgetProviderSession(CLINIC);
    },
    clearMarker: async () => {
      order.push("clearMarker");
    },
    end: () => {
      order.push("end");
      useProviderSessionStore.getState().endLogout();
    },
    ...overrides,
  };
  return { steps, order };
}

async function testLogoutPreservesDeviceCredentials(): Promise<void> {
  await pairedDeviceWithProvider();
  assert.equal(isSessionAuthenticated(), true);
  assert.ok(await readProviderSession(CLINIC));

  const { steps, order } = logoutSteps();
  await runProviderLogout(steps);

  assert.deepEqual(order, [
    "mark",
    "stopSync",
    "finalSync",
    "begin",
    "waitIdle",
    "revoke",
    "clearLocal",
    "clearMarker",
    "end",
  ]);
  // Only the provider session is revoked; no refresh token is sent.
  assert.deepEqual(logoutCalls, [{ body: {}, provider: "provider-token-1", bearer: null }]);
  assert.equal(await readProviderSession(CLINIC), null);
  assert.equal(await readProviderSession(CLINIC, OPERATOR_1), null);
  assert.equal(useProviderSessionStore.getState().session, null);
  assert.equal(useAuthStore.getState().user, null);
  assert.equal(isSessionAuthenticated(), false);

  assert.equal(vault.get(DEVICE_KEYS.active), "device-refresh");
  assert.equal(vault.get(DEVICE_KEYS.clinic), "device-refresh");
  assert.equal(vault.get(DEVICE_KEYS.recovery), "recovery-token");
  assert.equal(useAuthStore.getState().accessToken, "device-access");
  assert.equal(useAuthStore.getState().customerId, CLINIC);
  assert.equal(useAuthStore.getState().hasRefreshCredential, true);
}

async function testLoginAfterLogoutWithoutPairing(): Promise<void> {
  await pairedDeviceWithProvider();
  await runProviderLogout(logoutSteps().steps);

  const next = provider("provider-2", "provider-token-2");
  await establishProviderSession(
    next.user,
    next.session,
    useProviderSessionStore.getState().generation,
  );

  assert.equal(isSessionAuthenticated(), true);
  assert.equal(useAuthStore.getState().user?.id, "provider-2");
  assert.equal((await readProviderSession(CLINIC))?.token, "provider-token-2");
  assert.equal(await readProviderSession(CLINIC, OPERATOR_1), null);
  assert.equal((await readProviderSession(CLINIC, OPERATOR_2))?.token, "provider-token-2");
  assert.equal(vault.get(DEVICE_KEYS.clinic), "device-refresh");
}

async function testLogoutDuringSynchronization(): Promise<void> {
  await pairedDeviceWithProvider();
  let releaseSync: () => void = () => undefined;
  const syncRunning = new Promise<void>((resolve) => {
    releaseSync = resolve;
  });
  const staleLogin = provider("provider-1", "provider-token-stale");
  const staleGeneration = useProviderSessionStore.getState().generation;
  let headerDuringLogout: string | null = "unset";
  let staleWrite: boolean | null = null;

  const { steps, order } = logoutSteps({
    waitForSyncIdle: async () => {
      order.push("waitIdle");
      headerDuringLogout = readRequestCredentials().providerSessionToken;
      staleWrite = await persistProviderSession(staleLogin.session, staleGeneration);
      await syncRunning;
    },
  });

  const logout = runProviderLogout(steps);
  await new Promise((resolve) => setTimeout(resolve, 5));
  assert.equal(order.includes("revoke"), false, "revoke waits for the running sync");
  releaseSync();
  await logout;

  assert.equal(headerDuringLogout, null, "no provider credential is sent once logout begins");
  assert.equal(staleWrite, false, "a login response from before logout is not stored");
  assert.equal(await readProviderSession(CLINIC), null);
  assert.equal(vault.get(DEVICE_KEYS.clinic), "device-refresh");
}

async function testFailedLocalDeletionKeepsProviderLocked(): Promise<void> {
  await pairedDeviceWithProvider();
  const { steps, order } = logoutSteps({
    clearLocal: async () => {
      order.push("clearLocal");
      throw new Error("keychain unavailable");
    },
  });

  await assert.rejects(runProviderLogout(steps), /keychain unavailable/);
  assert.equal(order.includes("clearMarker"), false);
  assert.equal(order.includes("end"), false);
  assert.equal(useProviderSessionStore.getState().logoutInProgress, true);
  assert.equal(readRequestCredentials().providerSessionToken, null);
  assert.equal(isSessionAuthenticated(), false);
  useProviderSessionStore.getState().endLogout();
}

async function testInterruptedLogoutResumesWithoutDeviceWipe(): Promise<void> {
  await pairedDeviceWithProvider();
  let pending = true;
  const blocked = await resumePendingLogout({
    pending,
    logoutInProgress: false,
    begin: () => useProviderSessionStore.getState().beginLogout(),
    end: () => useProviderSessionStore.getState().endLogout(),
    wipe: async () => {
      const stored = await readProviderSession(CLINIC);
      await revokeProviderSessionBestEffort(stored?.token);
      await forgetProviderSession(CLINIC);
    },
    clearMarker: async () => {
      pending = false;
    },
  });

  assert.equal(blocked, true);
  assert.equal(pending, false);
  assert.equal(await readProviderSession(CLINIC), null);
  assert.equal(logoutCalls.at(-1)?.provider, "provider-token-1");
  assert.equal(vault.get(DEVICE_KEYS.active), "device-refresh");
  assert.equal(vault.get(DEVICE_KEYS.recovery), "recovery-token");
  assert.equal(useProviderSessionStore.getState().logoutInProgress, false);
}

async function main(): Promise<void> {
  await testLogoutPreservesDeviceCredentials();
  await testLoginAfterLogoutWithoutPairing();
  await testLogoutDuringSynchronization();
  await testFailedLocalDeletionKeepsProviderLocked();
  await testInterruptedLogoutResumesWithoutDeviceWipe();
  console.log("providerLogout: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
