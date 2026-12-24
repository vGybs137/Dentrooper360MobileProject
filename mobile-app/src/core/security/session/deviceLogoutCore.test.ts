import assert from "node:assert/strict";

import { useAuthStore } from "../state/authStore";
import { clearAllSecurityState } from "./clearAllSecurityState";
import { commitCredentialWrite } from "./commitCredentialWrite";
import { CredentialWriteRejectedError } from "./CredentialWriteRejectedError";
import { resumePendingLogout } from "./resumePendingLogout";
import { shouldDiscardStaleRefresh } from "./shouldDiscardStaleRefresh";

async function main(): Promise<void> {
  await testStaleEpochDoesNotWriteAndRevokes();
  await testMatchingEpochWrites();
  await testResumePendingLogoutBlocksRestore();
  await testInProgressLogoutBlocksRestoreWithoutSecondWipe();
  await testStaleRefreshDiscardedAcrossSwitchAndWipe();
  await testClearAllSecurityStateBumpsEpoch();
  console.log("deviceLogout: all assertions passed");
}

async function testStaleRefreshDiscardedAcrossSwitchAndWipe(): Promise<void> {
  assert.equal(shouldDiscardStaleRefresh("clinic-a", "clinic-a"), false);
  assert.equal(shouldDiscardStaleRefresh("clinic-b", "clinic-a"), true);
  assert.equal(shouldDiscardStaleRefresh(null, "clinic-a"), false);
  assert.equal(shouldDiscardStaleRefresh(null, null), false);
}

async function testClearAllSecurityStateBumpsEpoch(): Promise<void> {
  const before = useAuthStore.getState().sessionEpoch;
  await clearAllSecurityState();
  assert.equal(useAuthStore.getState().sessionEpoch, before + 1);
  assert.equal(useAuthStore.getState().logoutInProgress, false);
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
  let pending = true;
  let inProgress = false;
  let ended = false;
  let wiped = false;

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
    wipe: async () => {
      assert.equal(inProgress, true, "credentials are withheld while the wipe runs");
      wiped = true;
    },
    clearMarker: async () => {
      pending = false;
    },
  });

  assert.equal(blocked, true);
  assert.equal(wiped, true);
  assert.equal(pending, false);
  assert.equal(ended, true);
  assert.equal(inProgress, false);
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
