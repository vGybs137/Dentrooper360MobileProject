import assert from "node:assert/strict";
import Module from "node:module";

/**
 * rememberActiveClinicSession moved out of SettingsProfileCard in Phase 6.
 * It must read the refresh token and session epoch before its first await,
 * persist the token with that epoch, then remember the user profile.
 */

type AuthSnapshot = { refreshToken: string | null; sessionEpoch: number };

const calls: string[] = [];
let authState: AuthSnapshot = { refreshToken: "refresh-token", sessionEpoch: 7 };

const stubs: Record<string, unknown> = {
  "@/core/security": {
    useAuthStore: { getState: () => authState },
    persistClinicRefreshToken: async (
      customerId: string,
      token: string,
      epoch: number,
    ) => {
      calls.push(`persist:${customerId}:${token}:${epoch}`);
      authState = { refreshToken: "changed-token", sessionEpoch: epoch + 1 };
      return true;
    },
  },
  "@/core/database": {
    rememberClinicUserProfile: async (
      customerId: string,
      profile: { fullName?: string | null; email?: string | null },
    ) => {
      calls.push(`profile:${customerId}:${profile.fullName ?? ""}:${profile.email ?? ""}`);
    },
  },
};

const moduleInternals = Module as unknown as {
  _load: (request: string, ...rest: unknown[]) => unknown;
};
const originalLoad = moduleInternals._load;
moduleInternals._load = function load(request: string, ...rest: unknown[]) {
  if (request in stubs) {
    return stubs[request];
  }
  return originalLoad.call(this, request, ...rest);
};

async function run(): Promise<void> {
  const { rememberActiveClinicSession } = await import("./rememberActiveClinicSession");
  await rememberActiveClinicSession("clinic-a", {
    fullName: "Synthetic User",
    email: "user@example.test",
  });
  assert.deepEqual(calls, [
    "persist:clinic-a:refresh-token:7",
    "profile:clinic-a:Synthetic User:user@example.test",
  ]);

  calls.length = 0;
  authState = { refreshToken: null, sessionEpoch: 3 };
  await rememberActiveClinicSession("clinic-b", { fullName: "Other", email: null });
  assert.deepEqual(calls, ["profile:clinic-b:Other:"]);

  console.log("rememberActiveClinicSession: all assertions passed");
}

void run();
