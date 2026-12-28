import assert from "node:assert/strict";

import { ApiError, AUTH_ERROR_CODES } from "@/core/api";

import { isRecoverableRefreshFailure } from "./isRecoverableRefreshFailure";
import { isTerminalRefreshFailure } from "./refreshFailure";
import { runRefreshWithRecovery } from "./runRefreshWithRecovery";

function coded(status: number, code: string): ApiError {
  return new ApiError(code, status, [{ code, message: code }]);
}

async function testExpiredDeviceSessionUsesRecovery(): Promise<void> {
  for (const code of [AUTH_ERROR_CODES.refreshTokenExpired, AUTH_ERROR_CODES.sessionExpired]) {
    let recovered = 0;
    const result = await runRefreshWithRecovery({
      refresh: async () => {
        throw coded(401, code);
      },
      recover: async () => {
        recovered += 1;
        return "recovered-session";
      },
    });
    assert.equal(result, "recovered-session");
    assert.equal(recovered, 1);
  }
}

async function testRevokedOrTransientFailuresSkipRecovery(): Promise<void> {
  for (const error of [
    coded(401, AUTH_ERROR_CODES.sessionRevoked),
    coded(401, AUTH_ERROR_CODES.refreshTokenReuseDetected),
    coded(401, AUTH_ERROR_CODES.invalidRefreshToken),
    coded(403, AUTH_ERROR_CODES.deviceLocked),
    new ApiError("timeout", 0),
    new ApiError("server", 503),
  ]) {
    let recovered = false;
    await assert.rejects(
      runRefreshWithRecovery({
        refresh: async () => {
          throw error;
        },
        recover: async () => {
          recovered = true;
          return "never";
        },
      }),
      (thrown: unknown) => thrown === error,
    );
    assert.equal(recovered, false);
  }
}

async function testMissingRecoveryTokenRethrowsOriginal(): Promise<void> {
  const expired = coded(401, AUTH_ERROR_CODES.refreshTokenExpired);
  await assert.rejects(
    runRefreshWithRecovery({
      refresh: async () => {
        throw expired;
      },
      recover: async () => null,
    }),
    (thrown: unknown) => thrown === expired,
  );
  assert.equal(isTerminalRefreshFailure(expired), true);
}

async function testRecoveryFailureIsReported(): Promise<void> {
  const spent = coded(401, AUTH_ERROR_CODES.recoveryCredentialReuseDetected);
  await assert.rejects(
    runRefreshWithRecovery({
      refresh: async () => {
        throw coded(401, AUTH_ERROR_CODES.sessionExpired);
      },
      recover: async () => {
        throw spent;
      },
    }),
    (thrown: unknown) => thrown === spent,
  );
  assert.equal(isTerminalRefreshFailure(spent), true);
}

function testClassification(): void {
  for (const code of [
    AUTH_ERROR_CODES.invalidRefreshToken,
    AUTH_ERROR_CODES.refreshTokenExpired,
    AUTH_ERROR_CODES.refreshTokenReuseDetected,
    AUTH_ERROR_CODES.sessionExpired,
    AUTH_ERROR_CODES.sessionRevoked,
    AUTH_ERROR_CODES.deviceNotPaired,
    AUTH_ERROR_CODES.deviceSessionMismatch,
    AUTH_ERROR_CODES.invalidRecoveryCredential,
    AUTH_ERROR_CODES.recoveryCredentialExpired,
    AUTH_ERROR_CODES.recoveryCredentialRevoked,
  ]) {
    assert.equal(isTerminalRefreshFailure(coded(401, code)), true, code);
  }

  assert.equal(isTerminalRefreshFailure(coded(403, AUTH_ERROR_CODES.deviceLocked)), false);
  assert.equal(isRecoverableRefreshFailure(coded(401, AUTH_ERROR_CODES.sessionRevoked)), false);
  assert.equal(isRecoverableRefreshFailure(coded(401, AUTH_ERROR_CODES.sessionExpired)), true);
}

async function main(): Promise<void> {
  await testExpiredDeviceSessionUsesRecovery();
  await testRevokedOrTransientFailuresSkipRecovery();
  await testMissingRecoveryTokenRethrowsOriginal();
  await testRecoveryFailureIsReported();
  testClassification();
  console.log("refreshRecovery: all assertions passed");
}

void main().catch((error) => {
  console.error(error);
  process.exit(1);
});
