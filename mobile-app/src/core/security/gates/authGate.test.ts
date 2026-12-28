import assert from "node:assert/strict";

import { useAuthStore } from "../state/authStore";
import { useProviderSessionStore } from "../state/providerSessionStore";
import type { AuthUser } from "../types";

import { canEnterApp } from "./canEnterApp";
import { canUnlockSession } from "./canUnlockSession";
import { isDevicePaired } from "./isDevicePaired";
import { isOfflineAccessGranted } from "./isOfflineAccessGranted";
import { isSessionAuthenticated } from "./isSessionAuthenticated";

type State = {
  customerId: string | null;
  accessToken: string | null;
  user: AuthUser | null;
  hasRefreshCredential: boolean;
  offlineAccessGranted?: boolean;
  providerSessionFor?: string | null;
};

function set(state: State): void {
  useAuthStore.setState({
    customerId: state.customerId,
    accessToken: state.accessToken,
    user: state.user,
    hasRefreshCredential: state.hasRefreshCredential,
    offlineAccessGranted: state.offlineAccessGranted ?? false,
    logoutInProgress: false,
  });
  useProviderSessionStore.setState({
    logoutInProgress: false,
    session: state.providerSessionFor
      ? {
          token: "provider-token",
          providerId: state.providerSessionFor,
          customerId: "clinic-a",
          expiresAt: null,
          absoluteExpiresAt: null,
        }
      : null,
  });
}

const provider = { id: "p1", customerId: "clinic-a" } as AuthUser;

set({ customerId: null, accessToken: null, user: null, hasRefreshCredential: false });
assert.equal(isDevicePaired(), false);
assert.equal(canEnterApp(), false);

// Paired device after provider logout: device credentials only, password login next.
set({ customerId: "clinic-a", accessToken: "device", user: null, hasRefreshCredential: true });
assert.equal(isDevicePaired(), true);
assert.equal(isSessionAuthenticated(), false);
assert.equal(canUnlockSession(), false);

// Device access token and a saved provider without its session is not authenticated.
set({ customerId: "clinic-a", accessToken: "device", user: provider, hasRefreshCredential: true });
assert.equal(isSessionAuthenticated(), false);
assert.equal(canUnlockSession(), true);

set({
  customerId: "clinic-a",
  accessToken: "device",
  user: provider,
  hasRefreshCredential: true,
  providerSessionFor: "p1",
});
assert.equal(isSessionAuthenticated(), true);
assert.equal(canEnterApp(), true);
assert.equal(canUnlockSession(), false);

// Another provider's session never authenticates the saved provider.
set({
  customerId: "clinic-a",
  accessToken: "device",
  user: provider,
  hasRefreshCredential: true,
  providerSessionFor: "p2",
});
assert.equal(isSessionAuthenticated(), false);

// Provider logout in progress withholds authentication immediately.
set({
  customerId: "clinic-a",
  accessToken: "device",
  user: provider,
  hasRefreshCredential: true,
  providerSessionFor: "p1",
});
useProviderSessionStore.getState().beginLogout();
assert.equal(isSessionAuthenticated(), false);
useProviderSessionStore.getState().endLogout();

// Offline access needs the saved provider's restored session and no access token.
set({
  customerId: "clinic-a",
  accessToken: null,
  user: provider,
  hasRefreshCredential: true,
  offlineAccessGranted: true,
});
assert.equal(isOfflineAccessGranted(), false);
set({
  customerId: "clinic-a",
  accessToken: null,
  user: provider,
  hasRefreshCredential: true,
  offlineAccessGranted: true,
  providerSessionFor: "p1",
});
assert.equal(isOfflineAccessGranted(), true);
set({
  customerId: "clinic-a",
  accessToken: null,
  user: null,
  hasRefreshCredential: false,
  offlineAccessGranted: true,
});
assert.equal(isOfflineAccessGranted(), false);

console.log("authGate: all assertions passed");
