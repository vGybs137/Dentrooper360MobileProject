import assert from "node:assert/strict";
import { createRequire } from "node:module";

import type { AxiosResponse } from "axios";

import { httpClient, PROVIDER_SESSION_HEADER } from "@/core/api";

import { canUnlockSession } from "../gates/canUnlockSession";
import { hasActiveProviderSession } from "../gates/hasActiveProviderSession";
import { isOfflineAccessGranted } from "../gates/isOfflineAccessGranted";
import { isSessionAuthenticated } from "../gates/isSessionAuthenticated";
import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import type { AuthUser, ProviderSession } from "../types";
import { persistProviderSession } from "../vault/persistProviderSession";
import { readProviderSession } from "../vault/readProviderSession";

import { CredentialWriteRejectedError } from "./CredentialWriteRejectedError";
import { establishProviderSession } from "./establishProviderSession";
import { readRequestCredentials } from "./readRequestCredentials";
import { restoreProviderSession } from "./restoreProviderSession";

type SecureStoreStub = {
  getItemAsync: (key: string) => Promise<string | null>;
  setItemAsync: (key: string, value: string) => Promise<void>;
  deleteItemAsync: (key: string) => Promise<void>;
};

const vault = new Map<string, string>();
const secureStore = createRequire(__filename)("expo-secure-store") as SecureStoreStub;
let beforeRead: ((key: string) => void) | null = null;
secureStore.getItemAsync = async (key) => {
  beforeRead?.(key);
  return vault.get(key) ?? null;
};
secureStore.setItemAsync = async (key, value) => {
  vault.set(key, value);
};
secureStore.deleteItemAsync = async (key) => {
  vault.delete(key);
};

const revoked: string[] = [];
httpClient.defaults.adapter = async (config) => {
  const token = config.headers[PROVIDER_SESSION_HEADER];
  if (typeof token === "string") {
    revoked.push(token);
  }
  const response: AxiosResponse = { data: "", status: 204, statusText: "", headers: {}, config };
  return response;
};

const CLINIC_A = "clinic-a";
const CLINIC_B = "clinic-b";
const NOW = Date.parse("2026-06-01T00:00:00.000Z");

const OPERATOR_1 = "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa";
const OPERATOR_2 = "bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb";
const OPERATOR_9 = "99999999-9999-4999-8999-999999999999";

function operatorFor(providerId: string): string {
  if (providerId === "provider-2") {
    return OPERATOR_2;
  }
  if (providerId === "provider-9") {
    return OPERATOR_9;
  }
  return OPERATOR_1;
}

function session(providerId: string, token: string, customerId = CLINIC_A): ProviderSession {
  return {
    token,
    providerId,
    operatorId: operatorFor(providerId),
    customerId,
    expiresAt: "2026-06-01T01:00:00.000Z",
    absoluteExpiresAt: "2026-06-02T00:00:00.000Z",
  };
}

function user(id: string, customerId = CLINIC_A): AuthUser {
  return { id, operatorId: operatorFor(id), customerId } as AuthUser;
}

async function reset(savedUser: AuthUser | null): Promise<void> {
  vault.clear();
  revoked.length = 0;
  beforeRead = null;
  useProviderSessionStore.setState({ session: null, logoutInProgress: false });
  useAuthStore.setState({
    hasHydrated: true,
    customerId: CLINIC_A,
    user: savedUser,
    accessToken: null,
    refreshToken: null,
    hasRefreshCredential: true,
    logoutInProgress: false,
    offlineAccessGranted: false,
  });
}

async function store(value: ProviderSession): Promise<void> {
  assert.equal(
    await persistProviderSession(value, useProviderSessionStore.getState().generation),
    true,
  );
  useProviderSessionStore.setState({ session: null });
}

async function testStartupRestoresSavedProviderOnly(): Promise<void> {
  await reset(user("provider-1"));
  await store(session("provider-1", "token-1"));

  // Before restore: device credential and provider exist, nothing is signed in yet.
  assert.equal(canUnlockSession(), true);
  assert.equal(isSessionAuthenticated(), false);

  assert.equal(await restoreProviderSession(NOW), true);
  assert.equal(useProviderSessionStore.getState().session?.token, "token-1");
  assert.equal(hasActiveProviderSession(), true);
  // Restoring a provider session is not device authentication.
  assert.equal(isSessionAuthenticated(), false);
  useAuthStore.getState().setAccessToken("device-access");
  assert.equal(isSessionAuthenticated(), true);
  assert.equal(readRequestCredentials().providerSessionToken, "token-1");
}

async function testDeviceAuthenticationAloneIsNotProviderAuthentication(): Promise<void> {
  await reset(null);
  useAuthStore.getState().setAccessToken("device-access");
  assert.equal(isSessionAuthenticated(), false);
  assert.equal(canUnlockSession(), false);
  assert.equal(readRequestCredentials().providerSessionToken, null);
}

async function testMismatchedOrExpiredSessionIsDiscarded(): Promise<void> {
  await reset(user("provider-1"));
  await store(session("provider-2", "token-other"));
  assert.equal(await restoreProviderSession(NOW), false);
  assert.equal(await readProviderSession(CLINIC_A), null);
  assert.equal(useAuthStore.getState().user, null, "local state never picks another provider");

  await reset(user("provider-1"));
  await store({ ...session("provider-1", "token-old"), absoluteExpiresAt: "2026-05-01T00:00:00.000Z" });
  assert.equal(await restoreProviderSession(NOW), false);
  assert.equal(await readProviderSession(CLINIC_A), null);
  assert.equal(useAuthStore.getState().user, null);

  await reset(user("provider-1"));
  assert.equal(await restoreProviderSession(NOW), false, "a legacy install has no provider session");
  assert.equal(useAuthStore.getState().user, null);
  assert.equal(canUnlockSession(), false);
}

async function testCorruptRecordIsIgnored(): Promise<void> {
  await reset(user("provider-1"));
  await store(session("provider-1", "token-1"));
  const pointer = vault.get(`auth.providerSession.active.v1.${CLINIC_A}`);
  assert.ok(pointer);
  vault.set(pointer, "{not json");
  assert.equal(await readProviderSession(CLINIC_A), null);
  assert.equal(await restoreProviderSession(NOW), false);
}

async function testConcurrentLoginWinsOverRestore(): Promise<void> {
  await reset(user("provider-1"));
  await store(session("provider-1", "token-stored"));
  beforeRead = (key) => {
    if (key.startsWith("auth.providerSession.v1.")) {
      beforeRead = null;
      useProviderSessionStore.getState().setSession(session("provider-1", "token-fresh-login"));
    }
  };

  assert.equal(await restoreProviderSession(NOW), false);
  assert.equal(useProviderSessionStore.getState().session?.token, "token-fresh-login");
}

async function testStaleCredentialWritesAreRejected(): Promise<void> {
  await reset(user("provider-1"));
  const captured = useProviderSessionStore.getState().generation;
  useProviderSessionStore.getState().clearSession();
  assert.equal(await persistProviderSession(session("provider-1", "token-stale"), captured), false);
  assert.equal(await readProviderSession(CLINIC_A), null);

  await reset(user("provider-1"));
  const beforeLogout = useProviderSessionStore.getState().generation;
  useProviderSessionStore.getState().beginLogout();
  await assert.rejects(
    establishProviderSession(user("provider-1"), session("provider-1", "token-late"), beforeLogout),
    CredentialWriteRejectedError,
  );
  assert.equal(await readProviderSession(CLINIC_A), null);
  assert.deepEqual(revoked, ["token-late"], "a rejected login response is revoked, not stored");
  useProviderSessionStore.getState().endLogout();

  // A login response for a clinic that is no longer active is revoked.
  await reset(null);
  await assert.rejects(
    establishProviderSession(
      user("provider-1", CLINIC_B),
      session("provider-1", "token-b", CLINIC_B),
      useProviderSessionStore.getState().generation,
    ),
    CredentialWriteRejectedError,
  );
  assert.equal(await readProviderSession(CLINIC_B), null);
  assert.deepEqual(revoked, ["token-b"]);
}

async function testClinicSessionsAreIndependentlyKeyed(): Promise<void> {
  await reset(user("provider-1"));
  await store(session("provider-1", "token-a"));
  useAuthStore.setState({ customerId: CLINIC_B, user: user("provider-9", CLINIC_B) });
  await store(session("provider-9", "token-b", CLINIC_B));

  assert.equal((await readProviderSession(CLINIC_A))?.token, "token-a");
  assert.equal((await readProviderSession(CLINIC_B))?.token, "token-b");

  // Clinic A's provider session is never sent while clinic B is active.
  useProviderSessionStore.getState().setSession(session("provider-1", "token-a"));
  assert.equal(readRequestCredentials().providerSessionToken, null);
  assert.equal(hasActiveProviderSession(), false);
}

async function testOfflineAccessRequiresStoredProviderSession(): Promise<void> {
  await reset(user("provider-1"));
  useAuthStore.getState().setOfflineAccessGranted(true);
  assert.equal(isOfflineAccessGranted(), false);

  await store(session("provider-1", "token-1"));
  assert.equal(await restoreProviderSession(NOW), true);
  assert.equal(isOfflineAccessGranted(), true);
  assert.equal(isSessionAuthenticated(), false);
}

async function main(): Promise<void> {
  await testStartupRestoresSavedProviderOnly();
  await testDeviceAuthenticationAloneIsNotProviderAuthentication();
  await testMismatchedOrExpiredSessionIsDiscarded();
  await testCorruptRecordIsIgnored();
  await testConcurrentLoginWinsOverRestore();
  await testStaleCredentialWritesAreRejected();
  await testClinicSessionsAreIndependentlyKeyed();
  await testOfflineAccessRequiresStoredProviderSession();
  console.log("providerSessionRestore: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
