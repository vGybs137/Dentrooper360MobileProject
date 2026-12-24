import assert from "node:assert/strict";

import type { AuthSession } from "@/core/security";

import { runBiometricLogin, type BiometricLoginSteps } from "./runBiometricLogin";

const restored: AuthSession = {
  accessToken: "device-access",
  refreshToken: "device-refresh",
  expiresAt: new Date("2026-06-01T00:15:00.000Z"),
  user: null,
};

function steps(overrides: Partial<BiometricLoginSteps>): {
  steps: BiometricLoginSteps;
  calls: string[];
} {
  const calls: string[] = [];
  return {
    calls,
    steps: {
      canOffer: async () => true,
      hasStoredProvider: () => true,
      authenticate: async () => {
        calls.push("authenticate");
        return true;
      },
      restore: async () => {
        calls.push("restore");
        return restored;
      },
      hasActiveProviderSession: () => true,
      markUnlocked: () => {
        calls.push("unlock");
      },
      ...overrides,
    },
  };
}

async function main(): Promise<void> {
  const signedIn = steps({});
  assert.deepEqual(await runBiometricLogin(signedIn.steps), {
    status: "signed_in",
    session: restored,
  });
  assert.deepEqual(signedIn.calls, ["authenticate", "restore", "unlock"]);

  // After provider logout there is no saved provider: the prompt is not even shown.
  const loggedOut = steps({ hasStoredProvider: () => false });
  assert.deepEqual(await runBiometricLogin(loggedOut.steps), { status: "no_session" });
  assert.deepEqual(loggedOut.calls, []);

  // A device session without a restorable provider session never signs anyone in.
  const deviceOnly = steps({ hasActiveProviderSession: () => false });
  assert.deepEqual(await runBiometricLogin(deviceOnly.steps), { status: "no_session" });
  assert.equal(deviceOnly.calls.includes("unlock"), false);

  const cancelled = steps({ authenticate: async () => false });
  assert.deepEqual(await runBiometricLogin(cancelled.steps), { status: "cancelled" });
  assert.deepEqual(cancelled.calls, []);

  const unavailable = steps({ canOffer: async () => false });
  assert.deepEqual(await runBiometricLogin(unavailable.steps), { status: "unavailable" });

  // A network failure during restore propagates; it is not turned into a logout.
  const offline = steps({
    restore: async () => {
      throw new Error("offline");
    },
  });
  await assert.rejects(runBiometricLogin(offline.steps), /offline/);
  assert.equal(offline.calls.includes("unlock"), false);

  console.log("runBiometricLogin: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
