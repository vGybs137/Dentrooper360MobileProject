import assert from "node:assert/strict";

import { withSessionWriteLock } from "./sessionLock";
import { shouldDiscardStaleRefresh } from "./shouldDiscardStaleRefresh";

type SessionStore = {
  customerId: string | null;
  accessToken: string | null;
  refreshToken: string | null;
};

const store: SessionStore = {
  customerId: "clinic-a",
  accessToken: "access-a",
  refreshToken: "refresh-a",
};

let clearCalls = 0;

async function applyRefreshWrite(
  capturedCustomerId: string,
  accessToken: string,
  refreshToken: string,
): Promise<void> {
  await withSessionWriteLock(async () => {
    if (shouldDiscardStaleRefresh(store.customerId, capturedCustomerId)) {
      return;
    }

    store.customerId = capturedCustomerId;
    store.accessToken = accessToken;
    store.refreshToken = refreshToken;
  });
}

async function applyRefreshFailure(capturedCustomerId: string): Promise<void> {
  await withSessionWriteLock(async () => {
    if (shouldDiscardStaleRefresh(store.customerId, capturedCustomerId)) {
      return;
    }

    clearCalls += 1;
    store.accessToken = null;
    store.refreshToken = null;
  });
}

async function main(): Promise<void> {
  let releaseCommit!: () => void;
  const commitGate = new Promise<void>((resolve) => {
    releaseCommit = resolve;
  });

  const commit = withSessionWriteLock(async () => {
    await commitGate;
    store.customerId = "clinic-b";
    store.accessToken = "access-b";
    store.refreshToken = "refresh-b";
  });

  await Promise.resolve();

  const staleRefresh = applyRefreshWrite("clinic-a", "access-a2", "refresh-a2");
  releaseCommit();
  await commit;
  await staleRefresh;

  assert.equal(store.customerId, "clinic-b");
  assert.equal(store.accessToken, "access-b");
  assert.equal(store.refreshToken, "refresh-b");

  await applyRefreshFailure("clinic-a");
  assert.equal(clearCalls, 0);
  assert.equal(store.customerId, "clinic-b");
  assert.equal(store.accessToken, "access-b");
  assert.equal(store.refreshToken, "refresh-b");

  await applyRefreshWrite("clinic-b", "access-b2", "refresh-b2");
  assert.equal(store.accessToken, "access-b2");
  assert.equal(store.refreshToken, "refresh-b2");

  await applyRefreshFailure("CLINIC-B");
  assert.equal(clearCalls, 1);
  assert.equal(store.accessToken, null);
  assert.equal(store.refreshToken, null);
  assert.equal(store.customerId, "clinic-b");

  assert.equal(shouldDiscardStaleRefresh(null, "clinic-a"), false);
  assert.equal(shouldDiscardStaleRefresh("clinic-a", null), false);
  assert.equal(shouldDiscardStaleRefresh("clinic-a", "clinic-a"), false);

  console.log("sessionLock: all assertions passed");
}

void main();
