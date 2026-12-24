import assert from "node:assert/strict";
import { createRequire } from "node:module";

import type { AxiosResponse } from "axios";

import { apiAuthBinding, httpClient } from "@/core/api";

import { ClinicSwitchError } from "../ClinicSwitchError";
import { sessionMessagesBinding } from "../sessionMessagesBinding";
import { switchClinicSession } from "./switchClinicSession";

type SecureStoreStub = {
  getItemAsync: (key: string) => Promise<string | null>;
};

const vault = new Map<string, string>([
  ["auth.refreshToken.clinic.v1.clinic-b", "refresh-b"],
]);
const secureStore = createRequire(__filename)("expo-secure-store") as SecureStoreStub;
secureStore.getItemAsync = async (key) => vault.get(key) ?? null;

const bodies: unknown[] = [];
httpClient.defaults.adapter = async (config) => {
  bodies.push(JSON.parse(String(config.data)));
  const response: AxiosResponse = {
    data: {
      success: true,
      data: {
        access_token: "access-b",
        refresh_token: "refresh-b-rotated",
        expires_at: "2026-06-01T00:15:00.000Z",
      },
    },
    status: 200,
    statusText: "OK",
    headers: {},
    config,
  };
  return response;
};

apiAuthBinding.bind({
  getRequestCredentials: async () => ({
    accessToken: "access-a",
    providerSessionToken: "provider-a",
    scopeKey: "clinic-a|1|0",
  }),
  refreshForScope: async () => false,
  rejectProviderSession: async () => undefined,
});

sessionMessagesBinding.bind({
  sessionRefreshFailed: () => "refresh failed",
  biometricPrompt: () => "prompt",
  biometricEnablePrompt: () => "enable",
  clinicSyncBeforeSwitch: () => "sync first",
  clinicStillPending: () => "pending",
  clinicColdNeedsOnline: () => "online",
  clinicSwitchFailed: () => "failed",
  clinicSessionRequired: () => "session required",
  clinicNoActive: () => "no active",
  clinicSwitchDisabled: () => "disabled",
});

async function main(): Promise<void> {
  const session = await switchClinicSession({ customerId: "clinic-b", deviceId: "device-1" });
  assert.equal(session.accessToken, "access-b");
  assert.deepEqual(bodies, [
    { customer_id: "clinic-b", refresh_token: "refresh-b", device_id: "device-1" },
  ]);

  // A clinic without its own device credential is never entered with the current one.
  await assert.rejects(
    switchClinicSession({ customerId: "clinic-c", deviceId: "device-1" }),
    (error: unknown) => error instanceof ClinicSwitchError && error.message === "session required",
  );
  assert.equal(bodies.length, 1);

  console.log("switchClinicSession: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
