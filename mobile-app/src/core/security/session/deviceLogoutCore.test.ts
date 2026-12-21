import assert from "node:assert/strict";

import { commitCredentialWrite } from "./commitCredentialWrite";
import { CredentialWriteRejectedError } from "./CredentialWriteRejectedError";
import { resumePendingLogout } from "./resumePendingLogout";
import { wipeDeviceCredentials } from "./wipeDeviceCredentials";

type Vault = {
  clinicTokens: Record<string, string | null>;
  activeToken: string | null;
};

async function main(): Promise<void> {
  await testWipeRevokesAndDeletesEveryToken();
  await testStaleEpochDoesNotWriteAndRevokes();
  await testMatchingEpochWrites();
  await testResumePendingLogoutBlocksRestore();
  await testInProgressLogoutBlocksRestoreWithoutSecondWipe();
  console.log("deviceLogout: all assertions passed");
}

async function testWipeRevokesAndDeletesEveryToken(): Promise<void> {
  const vault: Vault = {
    clinicTokens: {
      "clinic-a": "token-a",
      "clinic-b": "token-b",
    },
    activeToken: "active-token",
  };
  const revoked: string[] = [];

  await wipeDeviceCredentials({
    loadSnapshot: async () => ({
      customerIds: ["clinic-a", "clinic-b"],
      clinicTokens: { ...vault.clinicTokens },
      activeToken: vault.activeToken,
      storedActiveToken: vault.activeToken,
    }),
    revoke: async (token) => {
      if (token === "token-b") {
        throw new Error("offline");
      }
      revoked.push(token);
    },
    clearClinicToken: async (customerId) => {
      delete vault.clinicTokens[customerId];
    },
    clearActiveSession: async () => {
      vault.activeToken = null;
    },
  });

  assert.deepEqual(revoked.sort(), ["active-token", "token-a"]);
  assert.equal(vault.activeToken, null);
  assert.equal("clinic-a" in vault.clinicTokens, false);
  assert.equal("clinic-b" in vault.clinicTokens, false);
}

async function testStaleEpochDoesNotWriteAndRevokes(): Promise<void> {
  let stored: string | null = null;
  const revoked: string[] = [];

  let rejected = false;
  try {
    await commitCredentialWrite({
      logoutInProgress: false,
      sessionEpoch: 2,
      capturedEpoch: 1,
      refreshToken: "rotated-token",
      revoke: async (token) => {
        revoked.push(token);
      },
      commit: async () => {
        stored = "rotated-token";
        return stored;
      },
    });
  } catch (error) {
    rejected = error instanceof CredentialWriteRejectedError;
  }

  assert.equal(rejected, true);
  assert.equal(stored, null);
  assert.deepEqual(revoked, ["rotated-token"]);

  stored = null;
  revoked.length = 0;
  try {
    await commitCredentialWrite({
      logoutInProgress: true,
      sessionEpoch: 2,
      capturedEpoch: 2,
      refreshToken: "during-logout",
      revoke: async (token) => {
        revoked.push(token);
      },
      commit: async () => {
        stored = "during-logout";
        return stored;
      },
    });
    rejected = false;
  } catch (error) {
    rejected = error instanceof CredentialWriteRejectedError;
  }

  assert.equal(rejected, true);
  assert.equal(stored, null);
  assert.deepEqual(revoked, ["during-logout"]);
}

async function testMatchingEpochWrites(): Promise<void> {
  const value = await commitCredentialWrite({
    logoutInProgress: false,
    sessionEpoch: 2,
    capturedEpoch: 2,
    refreshToken: "current-token",
    revoke: async () => {
      throw new Error("should not revoke");
    },
    commit: async () => "committed",
  });

  assert.equal(value, "committed");
}

async function testResumePendingLogoutBlocksRestore(): Promise<void> {
  const vault: Vault = {
    clinicTokens: { "clinic-a": "token-a" },
    activeToken: "active-token",
  };
  let pending = true;
  let inProgress = false;
  let ended = false;

  const blocked = await resumePendingLogout({
    pending,
    logoutInProgress: inProgress,
    begin: () => {
      inProgress = true;
    },
    end: () => {
      inProgress = false;
      ended = true;
    },
    wipe: () =>
      wipeDeviceCredentials({
        loadSnapshot: async () => ({
          customerIds: ["clinic-a"],
          clinicTokens: { ...vault.clinicTokens },
          activeToken: vault.activeToken,
          storedActiveToken: null,
        }),
        revoke: async () => undefined,
        clearClinicToken: async (customerId) => {
          delete vault.clinicTokens[customerId];
        },
        clearActiveSession: async () => {
          vault.activeToken = null;
        },
      }),
    clearMarker: async () => {
      pending = false;
    },
  });

  assert.equal(blocked, true);
  assert.equal(pending, false);
  assert.equal(ended, true);
  assert.equal(inProgress, false);
  assert.equal(vault.activeToken, null);
  assert.equal("clinic-a" in vault.clinicTokens, false);
}

async function testInProgressLogoutBlocksRestoreWithoutSecondWipe(): Promise<void> {
  let wiped = false;
  const blocked = await resumePendingLogout({
    pending: true,
    logoutInProgress: true,
    begin: () => {
      throw new Error("should not start a second logout");
    },
    end: () => {
      throw new Error("should not finish a second logout");
    },
    wipe: async () => {
      wiped = true;
    },
    clearMarker: async () => {
      throw new Error("in-progress logout owns the marker");
    },
  });

  assert.equal(blocked, true);
  assert.equal(wiped, false);
}

void main();
