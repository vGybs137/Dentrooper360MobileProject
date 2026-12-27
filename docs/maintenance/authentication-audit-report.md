# Authentication Refactoring — Phase 5 Security & Regression Audit Report

- **Branch:** `refactor/authentication-security-architecture`
- **Date:** 2026-12-24 (Phase 5); Final Acceptance Hardening update 2026-12-27
- **Audited Systems:** `backend-api/` (.NET 9 API, Application, Domain, Contracts, Infrastructure, Sync), `mobile-app/` (Expo / React Native), `sync-service/` (.NET 10 Windows Worker, Sync, Management, Manager, Wizard, WiX Installer)
- **Prior Phase Commits Verified on Branch:**
  - `890f5614` — Phase 1 (`backend-api`: independent `CoreSession`, `DeviceSession`, and `ProviderSession` persistence; EF migration `20261223202456_RefactorAuthenticationPhase1Sessions`)
  - `35ef207e` — Phase 2 (`backend-api`: provider session enforcement, 365-day registration recovery, machine-readable auth error codes)
  - `f8d6adf2` — Backend registration-revocation and pairing-isolation hardening
  - `30bbce94` — Phase 3 (`mobile-app`: separated device registration, device authentication, provider session, and local app-lock states)
  - `1001aa75` — Phase 4 (`sync-service` + `ISSUE-015`: Core session integration, server-clock refresh scheduling, persisted terminal blocks, `core-installation.json`, format-v2 DPAPI store, `503 CUSTOMER_VALIDATION_UNAVAILABLE`)

---

## 1. Requirement-to-Implementation-to-Test Traceability

| Req | Requirement Summary | Authoritative Implementation | Automated Test & Gate Coverage |
|-----|---------------------|------------------------------|--------------------------------|
| **1** | JWT signing isolation, claim validation, endpoint policies, persisted session validation, tenant binding, immediate revocation | `backend-api/src/Clinic.Application/Security/Tokens/JwtTokenService.cs` (`HS256`, distinct `CoreSigningKey` / `DeviceSigningKey`, `ClockSkew = 0`, `aud = Clinic.Core` / `Clinic.Device`, `token_kind = core` / `device`); `backend-api/src/Clinic.Application/Security/Options/JwtOptionsValidator.cs` (32-byte min, key inequality, non-Development placeholder rejection); `backend-api/src/Clinic.Api/Security/ClinicAuthenticationExtensions.cs` (`ValidateCoreTokenAsync` -> `core_sessions`; `ValidateDeviceTokenAsync` -> `device_sessions` + `device_pairings` + `provider_sessions`); `AuthPolicies.cs`; `MobileSyncAuthorizeAttribute.cs`; `CoreSyncAuthorizeAttribute.cs` | `JwtTokenServiceTests` (key separation, cross-scheme rejection, placeholder rejection); `AuthTokenSeparationAndEndpointPolicyTests`; `AuthPhase2LifecycleContractTests`; `MobileSyncControllerContractTests`; `CoreSyncControllerContractTests` |
| **2** | Credential lifecycles (`Core` 60m/90d, `Device` 10m/30d, `Provider` 7d idle / 30d max, `Recovery` 365d), atomic rotation, reuse detection, recovery restrictions, provider session independence | `JwtOptions.cs`; `SessionRefreshTokenService.cs` & `SessionRefreshTokenRepository.cs` (`UPDLOCK, ROWLOCK, HOLDLOCK` canonical lock order, single-use rotation, active-epoch reuse revocation); `RegistrationRecoveryCredentialService.cs` & `RegistrationRecoveryCredentialRepository.cs` (`expired`-only recovery, `409 RECOVERY_SESSION_NOT_EXPIRED`, `401 SESSION_REVOKED`, active-family reuse revocation); `ProviderSessionRepository.cs` (`7d` sliding / `30d` absolute; untouched by device refresh) | `RefreshTokenServiceTests`; `AuthPhase1SessionLifecycleTests`; `AuthPhase2LifecycleContractTests`; `Phase2SqlServerAuthIntegrationTests` (`7/7` real SQL Server concurrency, rollback, reuse, and epoch-isolation tests) |
| **3** | Cross-system workflows: QR pairing, provider login/logout, device refresh/recovery, clinic switching, unpairing, Core provisioning & sync | `DevicePairingService.cs` (2 clinics/device, 3 devices/customer, `503 CUSTOMER_VALIDATION_UNAVAILABLE`); `AuthService.cs` (`LoginAsync`, provider-only vs active-epoch registration `LogoutAsync`); `ClinicMembershipService.cs` (`SwitchClinicAsync`, `UnpairClinicAsync` FK cascade); `mobile-app/src/core/session/{ensureClinicDeviceSession,obtainClinicSession,switchClinic,removeClinic,completeProviderLogout}.ts`; `sync-service/src/Dentrooper360SyncService.Worker/Clinic/Auth/CoreAuthSessionService.cs` | `DevicePairingServiceTests`; `CoreCustomerAuthServiceTests`; `ClinicMembershipServiceTests`; `mobile-app` hardening suites (`refreshRecovery`, `switchClinicSession`, `providerLogout`, `providerSessionRestore`, `deviceLogout`, `phase5SessionIsolation`); `sync-service` `CoreAuthSessionServiceTests`, `ClinicApiClientAuthTests`, `ClinicSyncEngineTests` |
| **4** | Concurrency, transaction boundaries, stale requests, interrupted persistence, app restarts, network failure recovery | `SessionRefreshTokenRepository.cs` (single-transaction `device_id` binding + rotation + revocation); `mobile-app/src/core/security/session/{sessionLock,markLogoutPending,resumePendingLogout}.ts`, `src/core/session/{handleStaleSessionWrite,resumePendingProviderLogout,resumePendingClinicRemovals}.ts`, `src/core/session/refresh/runScopedRefresh.ts`; `sync-service` `DpapiCoreAuthRefreshTokenStore.cs` (`WriteThrough` temp-file atomic rename), `_persistPending` retry, 30s refresh completion timeout isolated from 20s photo slice budget | `Phase2SqlServerAuthIntegrationTests` (`SqlServer_MidTransactionFailureDuringRefreshAndRecovery_RollsBackAllPrecedingUpdates`, concurrent rotation/logout/login); `mobile-app` (`sessionLock`, `scopedRequestRetry`, `sessionVaultPersist`, `phase5SessionIsolation`); `sync-service` (`CoreAuthCredentialStorageTests`, `CoreAuthSessionServiceTests`) |
| **5** | Clinical endpoints require both device & provider auth; clinical audit attribution uses authenticated provider identity | `SyncController.cs` (`[Authorize(Policy = AuthPolicies.ProviderSession)]` + `[MobileSyncAuthorize]` on `mobile/pull`, `mobile/push`, `mobile/patient-photos`); `MobileSyncAuthorizationService.cs`; `MobileSyncService.cs` & `MobilePushAudit.cs` (`CreatedByProviderId`, `UpdatedByProviderId`, `DeletedByProviderId` stamped from `ProviderAuthContext.ProviderId`) | `AuthPhase2LifecycleContractTests` (`MobileSyncEndpoints_RequireProviderSession_AndStampAuthenticatedProviderAudit`); `MobileSyncControllerContractTests`; `MobileSyncAuthorizationServiceTests` |
| **6** | Credential storage, logging, error responses, configuration, rate limiting, DB constraints, migration safety | `AuthErrorCodes.cs`; `EfAuthAuditService.cs` (secret/hash redaction + safe key allowlist); `ProviderPasswordProtector.cs` (`CryptographicOperations.FixedTimeEquals`); `AuthController.cs` + `ClinicRateLimiter.cs` (`30/min/IP` on all 9 auth endpoints; `600/min` sync); `20261223202456_RefactorAuthenticationPhase1Sessions.cs` (unique token-hash indexes, cascading FKs); `mobile-app/src/core/api/httpClient.ts` (header/string-body/photo redaction) & `assertReleaseApiUrl.ts`; `sync-service` DPAPI `LocalMachine` + `ProgramDataAcl` | `CrmCustomerValidationClientTests`; `AuthPhase2LifecycleContractTests`; `mobile-app` `apiBaseUrl.test.ts`, `phase5SessionIsolation.test.ts`; `sync-service` `ProgramDataAclTests`, `CoreAuthCredentialStorageTests`, `TenantRegistryStoreTests` |
| **7** | Obsolete authentication code, contracts, config, tests, and docs removed after dependency verification | Removed backend `NotSupportedException` recovery shims, legacy API-key lookup repository methods, dead `RevokeAsync`/`UpdatePasswordHashAsync`, `SecurityClaimTypes.AccountId`; removed mobile `setSession.ts`, `getNextRefreshAt.ts`, `logoutRequest.ts`, `refreshRequest.ts`, `useRefreshToken`; removed `DpapiCoreAuthRefreshTokenStore()` unused ctor; cleaned stale `GET /api/sync/core/status` & 7-day refresh docs | Verified via `Clinic.slnx` Release build (`0 warnings, 0 errors`), `mobile-app` `npm run check` (`0` architecture/naming/baseline/typecheck findings), `Dentrooper360SyncService.slnx` + MSI Release builds (`0` errors) |
| **8** | Auth known-issues review & classification; updated security docs, API contracts, and cutover instructions | `docs/maintenance/known-issues.md` (`ISSUE-006` Remediated; `ISSUE-015` & `ISSUE-061` Remediated; Phase 5 notes on `ISSUE-007`, `ISSUE-042`, `ISSUE-063`, `ISSUE-067`); `backend-api/src/Clinic.Api/Security/MODULE.md`; `backend-api/src/Clinic.Application/Security/{MODULE,CUTOVER}.md`; `mobile-app/src/core/security/MODULE.md`; `mobile-app/docs/security-boundaries.md`; `sync-service/docs/{Tenant-Registry,Synchronization-Service-Architecture}.md` | Verified against live code and classified in Section 4 below |

---

## 2. Phase 5 Security & Correctness Findings and Remediation Evidence

All **14** confirmed defects discovered during the Phase 5 audit were remediated and covered by automated regression tests without weakening any security invariant or policy gate:

### 2.1 Backend (`backend-api/`)

1. **BE-1 (High — QR Re-Pair Epoch Isolation Across Logout, Refresh Reuse, and Recovery Reuse) — RESOLVED**
   - **Finding:** `DevicePairingService.PairAsync` preserves `DevicePairing.Id` when re-pairing an existing `(DeviceId, CustomerId)` slot. Previously, presenting a historical pre-re-pair `device_refresh` token to `POST /api/auth/logout` or replaying a historical pre-re-pair refresh/recovery token triggered registration-wide `RevokeByRegistrationAsync(DevicePairingId)`, wiping the newly re-paired active `DeviceSession`, `ProviderSession`, and `RegistrationRecoveryCredential`.
   - **Remediation:** Scoped `SessionRefreshTokenRepository.RevokeFamilyByRefreshHashAsync` to invoke registration-wide logout revocation only when the parent `DeviceSession` is still active (`RevokedAt == null`), scoped refresh reuse revocation (`BelongsToActivePairingEpoch*`) to the current pairing epoch (including recovery-superseded chains within the same epoch), and scoped `RegistrationRecoveryCredentialRepository` reuse revocation to the active `FamilyId`.
   - **Evidence:** `AuthPhase2LifecycleContractTests.QrRepair_IsolatesPostRepairRegistrationFromHistoricalRefreshLogoutAndReplay`, `Phase2SqlServerAuthIntegrationTests.SqlServer_QrRepairEpochIsolation_And_AtomicDeviceMismatchRevocation`.

2. **BE-2 (High — Single-Transaction Atomic `device_id` Binding on `POST /api/auth/refresh`) — RESOLVED**
   - **Finding:** `AuthService.RefreshAsync` previously rotated `SessionRefreshToken` in one transaction and checked `rotated.DeviceId != requestDeviceId` afterward in a second transaction, briefly committing a replacement refresh token row before revoking it.
   - **Remediation:** Added `expectedDeviceId` to `ISessionRefreshTokenService.RotateAsync` / `ISessionRefreshTokenRepository.RotateByHashAsync` (`SessionRefreshStatus.DeviceMismatch`) so `device_id` mismatches revoke the active registration inside the same SQL transaction without ever inserting a replacement token row.
   - **Evidence:** `AuthPhase2LifecycleContractTests.Refresh_DeviceMismatch_AtomicallyRevokesRegistrationWithoutIssuingReplacementToken_AndAuditPreservesTokenKind`, `Phase2SqlServerAuthIntegrationTests.SqlServer_QrRepairEpochIsolation_And_AtomicDeviceMismatchRevocation`.

3. **BE-3 (Medium — Audit Classification Metadata Preservation, Secret Redaction & Empty Anonymous Logout Suppression) — RESOLVED**
   - **Finding:** `EfAuthAuditService` matched substring `"token"` on key names, redacting safe `"token_kind"` (`"device"` / `"core"`) into `"[REDACTED]"` while missing `"hash"` / `"salt"` keys, and empty anonymous `{}` calls to `POST /api/auth/logout` wrote unauthenticated `AuthAuditLog` rows.
   - **Remediation:** Allowlisted safe classification keys (`token_kind`, `pair_kind`, `product_id`, etc.) while redacting `password`, `token`, `secret`, `api_key`, `apikey`, `credential`, `authorization`, `hash`, `salt`; suppressed audit writes when `POST /api/auth/logout` carries neither a refresh token nor a provider session header.
   - **Evidence:** `AuthPhase2LifecycleContractTests.Refresh_DeviceMismatch_AtomicallyRevokesRegistrationWithoutIssuingReplacementToken_AndAuditPreservesTokenKind`.

4. **BE-4 (Medium — Tenant-Scoped Provider Login Updates [`ISSUE-006`], Constant-Time Salted Hash Comparison & Non-Dev Placeholder Signing Key Rejection) — RESOLVED**
   - **Finding:** `AuthProviderRepository.UpdateLoginSuccessAsync` and `UpdateLoginFailureAsync` queried `Providers` by `Id` without `CustomerId`; `ProviderPasswordProtector.VerifySaltedHash` compared base64 strings with `string.Equals`; `JwtOptionsValidator` did not reject committed development placeholder keys outside `Development`/`Testing`.
   - **Remediation:** Scoped provider login updates by `CustomerId && Id` (and deleted dead `UpdatePasswordHashAsync`), switched `VerifySaltedHash` to `CryptographicOperations.FixedTimeEquals` on raw digest bytes, and added `JwtOptionsValidator.ContainsDevelopmentPlaceholder` + startup `IHostEnvironment` enforcement.
   - **Evidence:** `JwtTokenServiceTests`, `CoreCustomerAuthServiceTests`, `AuthPhase2LifecycleContractTests`.

5. **BE-5 (Low-Medium — Auth Endpoint Rate Limiting & Stale `X-Provider-Session` Isolation on Device-Only Endpoints) — RESOLVED**
   - **Finding:** Five `AuthController` actions (`Logout`, `Me`, `Clinics`, `SwitchClinic`, `UnpairClinic`) lacked `[EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]`, and sending a stale/expired `X-Provider-Session` header on `DeviceSession`-only endpoints (`login`, `clinics`, `switch-clinic`, `unpair-clinic`) caused `ValidateDeviceTokenAsync` to fail the request instead of leaving `Provider = null`.
   - **Remediation:** Applied `[EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]` to all 9 `AuthController` endpoints and gated strict `X-Provider-Session` failure in `ValidateDeviceTokenAsync` to endpoints carrying `AuthPolicies.ProviderSession`.
   - **Evidence:** `AuthPhase2LifecycleContractTests`.

### 2.2 Mobile Application (`mobile-app/`)

*(Remediated with zero edits to `architecture-policy.json`, `architecture-baseline.json`, or any `contentSha256`-locked file.)*

6. **MOB-1 (High — `mode=add` Secondary Clinic Login Failing with `403 DEVICE_SESSION_MISMATCH`) — RESOLVED**
   - **Finding:** Pairing a second clinic via `QrScannerScreen` (`mode=add`) saved Clinic B's tokens in the per-clinic vault while leaving Clinic A's `DeviceSession` JWT active in memory, causing Clinic B's `POST /api/auth/login` to send Clinic A's Bearer token with `customer_id = B` (`403 DEVICE_SESSION_MISMATCH`).
   - **Remediation:** Added `ensureClinicDeviceSession(customerId)` and invoked it in `useLoginMutation` before `login(...)` so Clinic A's refresh token is archived, prior clinic provider state is cleared from memory, and Clinic B's `DeviceSession` + SQLite context are active before authenticating the provider.
   - **Evidence:** `src/core/session/phase5SessionIsolation.test.ts`.

7. **MOB-2 (High — Switching to a Clinic Without a Provider Session Triggering `401 PROVIDER_SESSION_REQUIRED` & Stuck Route) — RESOLVED**
   - **Finding:** `finishClinicHandoff` returned `shouldSync = true` even when `restoreClinicProviderSession(targetId)` returned `false` (no signed-in provider on target clinic), causing `switchClinic` to run `synchronize()` without `X-Provider-Session` (`401 PROVIDER_SESSION_REQUIRED`) and `useSwitchClinicMutation` / `useRemoveClinicMutation` to navigate to `/(tabs)/schedule` instead of `/(auth)/login`.
   - **Remediation:** Gated `shouldSync` in `finishClinicHandoff.ts` on `providerRestored` and updated `useSwitchClinicMutation.ts` and `useRemoveClinicMutation.ts` to route to `/(auth)/login?customerId=...` whenever `hasActiveProviderSession()` is `false`.
   - **Evidence:** `switchClinicSession.test.ts`, `phase5SessionIsolation.test.ts`.

8. **MOB-3 (High — Concurrent Stale Refresh & Wipe Isolation Across Clinics) — RESOLVED**
   - **Finding:** If Clinic A's refresh completed or failed terminally after Clinic B became active, `persistSession` discarded Clinic A's rotated single-use refresh token (stranding Clinic A's consumed token on disk) or `sessionRefresh.ts` cleared Clinic B's active session on a stale failure; `clearAllSecurityState` and `removeClinic` also did not bump `sessionEpoch`, and `clearApplicationData` did not stop periodic/connectivity sync schedulers before draining syncs.
   - **Remediation:** Added `handleStaleSessionWrite.ts` (archiving rotated tokens into `persistClinicRefreshToken(capturedCustomerId, ...)` when still registered, or throwing `CredentialWriteRejectedError` for revocation if removed/wiped), isolated stale refresh terminal errors in `refreshSession.ts`, cleared per-clinic refresh tokens in `clearSessionWithinLock.ts`, bumped `sessionEpoch` in `clearAllSecurityState.ts` and `removeClinic.ts`, and stopped periodic/connectivity sync in `clearApplicationData.ts`.
   - **Evidence:** `deviceLogoutCore.test.ts`, `phase5SessionIsolation.test.ts`.

9. **MOB-4 (Medium-High — Secondary/Inactive Clinic 365-Day Registration Recovery) — RESOLVED**
   - **Finding:** `activateClinicFromStoredRefresh`, `switchClinic`, `issueDeviceAccessToken`, and `removeClinic` only used 30-day refresh tokens and could not recover an expired secondary clinic via its 365-day `registration_recovery_token`.
   - **Remediation:** Added `exchangeRecoveryCredential.ts` and `obtainClinicSession.ts` so secondary/inactive clinic activation, switching, and token issuance transparently fall back to 365-day registration recovery ONLY on `REFRESH_TOKEN_EXPIRED` / `SESSION_EXPIRED` (never on revoked/reused credentials).
   - **Evidence:** `refreshRecovery.test.ts`, `phase5SessionIsolation.test.ts`.

10. **MOB-5 (Medium — `__DEV__` HTTP Log Redaction on Retried String Bodies & Patient Photos; Reactive `AuthGate`) — RESOLVED**
    - **Finding:** Axios serializes `config.data` to a JSON string before 401 retries, bypassing object-only `redact()` / `summarizeSyncPayload()` in `__DEV__`; `patientPhotoSync.ts` did not set `summarizeLogBody: true`; `AuthGate.tsx` read non-reactive `hasActiveProviderSession()`.
    - **Remediation:** Added `parseBodyForLog`, `summarizePhotoPayload`, and `api_key` / `device_api_key` redaction in `httpClient.ts`, enabled `summarizeLogBody: true` in `patientPhotoSync.ts`, and subscribed `AuthGate.tsx` to `useHasActiveProviderSession()`.
    - **Evidence:** `authGate.test.ts`, `phase5SessionIsolation.test.ts`.

### 2.3 Windows Sync Service (`sync-service/`)

11. **SS-1 (High — Unblocking Persisted Terminal Blocks in Manager When Stopped or Unchanged & Pre-Load Cache Invalidation) — RESOLVED**
    - **Finding:** Clicking **Save** in Manager on a blocked tenant without changing text fields skipped `InvalidateCaches` (`RequiresCacheInvalidation == false`), saving while the Windows Service was stopped left `"blocked"` `clinic-core-refresh.bin` on disk, and `TenantAuthSessionProvider.Remove` was a no-op if the session had not been instantiated in memory yet after a restart.
    - **Remediation:** Added `ClinicRefreshStateStore` in `Management` (deleting blocked/unreadable `clinic-core-refresh.bin` during `TenantRegistryStore.Upsert` and `HostServiceConfigStore.Save` while preserving healthy active tokens on SQL-only edits), included `HasBlockedOrUnreadableCredential` in Manager cache-invalidation checks, reloaded `ITenantRegistry` on `ReloadHostSettings` / `InvalidateCaches`, and updated `TenantAuthSessionProvider.Remove` to delete `clinic-core-refresh.bin` on disk via `ITenantRegistry` even before in-memory session creation.
    - **Evidence:** `TenantRegistryStoreTests.Upsert_clears_blocked_refresh_marker_when_reauthorizing_without_touching_active_refresh_on_sql_only_save`, `TenantResourceTests.Auth_session_provider_remove_deletes_persisted_block_before_session_is_loaded_in_memory`.

12. **SS-2 (Medium-High — Single-Use Refresh Rotation Protected from `PersonPhotoSyncOrchestrator`'s 20s Slice Timer) — RESOLVED**
    - **Finding:** Background historical photo sync passed a 20-second `CancelAfter(Budget)` token into `ClinicApiClient` -> `CoreAuthSessionService.GetAccessTokenAsync`; if that slice timer fired while `POST /api/auth/refresh` was mid-flight, cancelling the HTTP read dropped the rotated single-use refresh token and caused `REFRESH_TOKEN_REUSE_DETECTED` on the next sync.
    - **Remediation:** Isolated `CoreAuthSessionService.RefreshUnlockedAsync` once `_gate` is acquired using a bounded 30-second rotation completion timeout, and added 5-second remaining-budget pre-checks before starting photo HTTP batches in `PersonPhotoSyncOrchestrator`.
    - **Evidence:** `CoreAuthSessionServiceTests.Short_lived_caller_cancellation_mid_refresh_does_not_abort_single_use_token_rotation`.

13. **SS-3 (Medium — Per-Run `EstablishAsync`, `ProductId`-Tamper Block Enforcement & Resilient Legacy Rebind) — RESOLVED**
    - **Finding:** `ClinicSyncEngine.RunAsync` skipped `EstablishAsync` once `HasSession` became true even after access-token expiry or `productId` changes; `LoadPersistedUnlocked` checked `ProductId` before `IsBlocked` (allowing a `productId` edit to ignore a `SESSION_REVOKED` block); and `RebindUnlockedAsync` blocked a working migrated session if the host's provisioning key had been rotated (`INVALID_API_KEY`).
    - **Remediation:** `ClinicSyncEngine.RunAsync` now calls `EstablishAsync` on every run, `HasSession` checks `HasUsableAccessToken`, `LoadPersistedUnlocked` enforces `IsBlocked` for matching `CustomerId` before `ProductId` comparison, and `RebindUnlockedAsync` restores and keeps the working unbound session if opportunistic re-provisioning fails.
    - **Evidence:** `CoreAuthSessionServiceTests.Blocked_persisted_state_cannot_be_bypassed_by_changing_product_id_and_has_session_reflects_expiry`, `CoreAuthSessionServiceTests.Legacy_rebind_terminal_provisioning_failure_preserves_working_unbound_session`.

14. **SS-4 (Low — Uninstall Secret Cleanup & Obsolete Constructor Removal) — RESOLVED**
    - **Finding:** `RuntimeConfigStore.DeleteRuntimeFiles()` left `clinic-api-secret.bin`, `clinic-core-refresh.bin`, `core-installation.json`, and `photo-sync.state.json` behind in `ProgramData` on uninstall; `DpapiCoreAuthRefreshTokenStore()` had an unused parameterless constructor.
    - **Remediation:** Updated `RuntimeConfigStore.DeleteRuntimeFiles()` to delete all Clinic auth/state files on uninstall and removed the unused `DpapiCoreAuthRefreshTokenStore()` constructor.

---

## 3. Complete Verification Results vs. Original Baseline

*(No SQL queries or tests were executed against any Core database. Excluded destructive/non-isolated suites per workspace rules: `PersonPhotoSqlServerWorkflowTests` and `LifecycleIntegrationTests`.)*

| Project & Check | Original Baseline | Phase 5 Final Outcome | Delta / Assessment |
|-----------------|-------------------|-----------------------|--------------------|
| `backend-api`: `dotnet build Clinic.slnx -c Release` | `0 warnings, 0 errors` | **`0 warnings, 0 errors`** | Clean; zero warnings/errors |
| `backend-api`: Safe test suite (`FullyQualifiedName!~PersonPhotoSqlServerWorkflowTests`) | `372 Passed, 7 Skipped, 1 Failed` (`Payment_MissingRequiredCurrency_SkipsTheRow`) | **`374 Passed, 8 Skipped, 1 Failed`** (`Payment_MissingRequiredCurrency_SkipsTheRow` only) | **Zero regressions** (`+2` new unit/contract tests passing; `1` skipped SQL test moved to SQL suite; `1` pre-existing non-auth failure `ISSUE-001` / `ISSUE-014`) |
| `backend-api`: Isolated synthetic SQL Server auth suite (`CLINIC_SYNC_SQL_INTEGRATION=1`, `Phase2SqlServerAuthIntegrationTests`) | `6 Passed, 0 Failed` (pre-Phase-5) | **`7 Passed, 0 Failed`** | **100% Pass** (`+1` real SQL Server epoch-isolation & atomic `device_id`-mismatch transaction test; ephemeral DB dropped cleanly) |
| `backend-api`: `dotnet list Clinic.slnx package --vulnerable --include-transitive` | `Microsoft.Bcl.Cryptography` `10.0.2` (`GHSA-jhxf-6qff-p2jg`, High) | `Microsoft.Bcl.Cryptography` `10.0.2` (`GHSA-jhxf-6qff-p2jg`, High) | Unchanged pre-existing transitive advisory (`ISSUE-004`) |
| `mobile-app`: `npm run check` (all 9 deterministic gates) | Exit `0` (`45` hardening suites, `69` validator tests) | **Exit `0`** (`typecheck`, `lint:ci`, `check:architecture`, `check:naming`, `check:responsibilities`, `check:baseline-integrity`, `test:validation` `69/69`, `test:hardening` **`46/46`**, `i18n:check`) | **100% Pass** (`0` policy/lint/type findings; `+1` `phase5SessionIsolation` suite) |
| `mobile-app`: `npm run audit:ci` | Exit `1` (pre-existing npm advisories / unapproved proposed exceptions) | Exit `1` (`7` packages, `5` pending proposed exceptions, `domutils`/`css-select`/`plist`) | Unchanged pre-existing dependency state (`ISSUE-032`) |
| `sync-service`: `dotnet build Dentrooper360SyncService.slnx -c Release` | `0 errors`, `8` `NU1902`/`NU1903` warnings | **`0 errors`**, `8` `NU1902`/`NU1903` warnings | Clean; zero errors |
| `sync-service`: Safe test suite (`!~PersonPhotoSqlServerWorkflowTests&!~LifecycleIntegrationTests`) | `426 Passed, 0 Failed` (`Worker 231, Wizard 159, Management 21, Sync 15`) | **`431 Passed, 0 Failed`** (`Worker 235, Wizard 159, Management 22, Sync 15`) | **100% Pass** (`+5` Phase 5 auth/storage/isolation tests; zero failures) |
| `sync-service`: WiX MSI installer (`Dentrooper360SyncService.Installer.wixproj -c Release`) | Builds unsigned `Dentrooper360SyncService.msi` | **Exit `0`** (`Dentrooper360SyncService.msi` produced cleanly) | Packaging verified |
| `sync-service`: `dotnet list Dentrooper360SyncService.slnx package --vulnerable --include-transitive` | `System.Security.Cryptography.Pkcs` `9.0.11` (`GHSA-846f-f764-76mx`, `GHSA-2fmv-rv2c-59x7`) | `System.Security.Cryptography.Pkcs` `9.0.11` (`GHSA-846f-f764-76mx`, `GHSA-2fmv-rv2c-59x7`) | Unchanged pre-existing transitive advisories (`ISSUE-019`) |

---

## 4. Classification of Authentication Known Issues & Remaining Release Blockers

### 4.1 Auth-Related Known Issues Classification

| Issue ID | Summary | Phase 5 Classification | Notes |
|----------|---------|------------------------|-------|
| `ISSUE-006` | Provider login updates queried by `ProviderId` without `CustomerId` | **Resolved (Phase 5)** | Scoped `UpdateLoginSuccessAsync` & `UpdateLoginFailureAsync` by `CustomerId && Id`; removed dead `UpdatePasswordHashAsync`. |
| `ISSUE-015` | CRM transport/server failures mapped to `CUSTOMER_INVALID` | **Resolved (Phase 4)** | Returns `503 CUSTOMER_VALIDATION_UNAVAILABLE`; pairing does not increment lockout counter; Sync Service backs off without blocking. |
| `ISSUE-061` | Windows Sync Service omitted `installationId` on `verify-customer` | **Resolved (Phase 4)** | Persists per-tenant `core-installation.json` and sends `installationId` on every `verify-customer` request. |
| `ISSUE-005` | Provider password verification accepts legacy Core/desktop hashes | **Deferred (By Design)** | Required for desktop/mobile password interchangeability (`CUTOVER.md`); `VerifySaltedHash` hardened to constant-time comparison in Phase 5. |
| `ISSUE-007` | Development JWT placeholder in `appsettings.Development.json` | **Deferred (Mitigated in Phase 5)** | Startup validation now refuses placeholder signing keys in any environment outside `Development`/`Testing`. |
| `ISSUE-010` | Auth audit persistence failures logged without aborting auth | **Deferred** | Intentional availability trade-off; Phase 5 fixed `token_kind` redaction and secret-key redaction. |
| `ISSUE-013` | `IsPermissionAllowed` hook allows any authenticated principal | **Deferred (Out of Scope)** | Fine-grained RBAC / provider-panel authorization explicitly deferred by task constraints. |
| `ISSUE-016` | `GET /api/sync` returns empty `200 OK` under `AuthenticatedSession` | **Deferred (Compatibility)** | Protected public compatibility route (`coding-standards.md` Section 5). |
| `ISSUE-021`, `ISSUE-022` | Generated runtime SQL credential derivation & legacy TripleDES license cipher | **Deferred (Out of Scope)** | Core SQL provisioning and Core license format outside authentication refactoring scope. |
| `ISSUE-023`, `ISSUE-066` | Shared static `X-Api-Key` (`Crm:ApiKey`) fallback & non-enforceable server-side installation revocation | **Deferred (Requires CRM Change)** | Modifying CRM provisioning is prohibited by task constraints; client-side terminal block enforced in Phase 4/5. |
| `ISSUE-042` | `__DEV__` HTTP logging of non-sync fields | **Deferred (Auth/Photo Mitigated in Phase 5)** | Stringified retry bodies, `api_key`/`device_api_key`, and `patient-photos` payloads are now redacted/summarized. |
| `ISSUE-043`, `ISSUE-044` | Preference storage via SecureStore helper & web `sessionStorage` fallback | **Deferred** | Production mobile targets are native iOS/Android only (`ISSUE-038`). |
| `ISSUE-062` | Anonymous failed `pair` attempts with known `device_id` can trigger 10m temporary `DEVICE_LOCKED` | **Deferred (Low)** | Rate-limited (`30/min/IP`) and non-destructive (never overwrites registration or revokes refresh/recovery tokens). |
| `ISSUE-063` | Hash-pinned `sessionRefresh.ts` single-flight promise not keyed by clinic | **Deferred (Mitigated)** | Stale writes now archive into the captured clinic vault and reject the mixed result. The hash-locked recycle path itself is unchanged. |
| `ISSUE-064` | Unsynced offline rows after provider logout sync under next signed-in provider | **Deferred (Production limitation)** | Local database isolation and per-row authoring attribution remain out of this authentication scope. |
| `ISSUE-065` | Offline provider logout deletes local token immediately without queued server revocation | **Remediated (Final Acceptance Hardening)** | Durable revocation-only obligation; live session access is removed immediately. |
| `ISSUE-067` | Network drop after server commits refresh rotation triggers reuse block on next refresh | **Deferred (Production limitation)** | Phase 5 removed photo-slice cancellation as a cause. A lost refresh response can still block Windows authentication until an operator reset. |
| `ISSUE-068` | Manager cache reset deletes local `clinic-core-refresh.bin` without calling `/api/auth/logout` | **Remediated (Final Acceptance Hardening)** | Best-effort server revoke with documented local-reset fallback. |
| `ISSUE-069` | Custom `tenants.json` entries manually pointed at identical `directory` path share credential files | **Remediated (Final Acceptance Hardening)** | Overlapping tenant directories are rejected or skipped. |

### 4.2 Authentication completion and production readiness

Authentication refactoring acceptance for Phases 1–5, plus the Final Acceptance Hardening items on this branch, is complete for the scoped session, pairing, recovery, provider-logout, and Windows credential-isolation work. That completion is not production readiness.

- **Authentication architecture acceptance:** the scoped authentication defects recorded for this refactoring, including the Final Acceptance Hardening findings, are implemented and covered by the targeted suites listed in Section 7.
- **Production readiness limitations that remain:**
  1. **`ISSUE-066`:** Core provisioning still trusts the shared Clinic API key. Revoking a `CoreSession` does not prevent a holder of that key from provisioning a new session.
  2. **`ISSUE-067`:** A lost Core refresh response after the server commits rotation still blocks Windows Sync Service authentication until an operator reset.
  3. **Deferred clinical authorization (`ISSUE-013`):** authenticated callers are not yet constrained by fine-grained clinical permissions.
  4. **Local database isolation (`ISSUE-064` and related provider-data work):** clinic databases remain shared across providers on a paired device. Unsynced rows left after provider logout can be pushed under the next signed-in provider.
  5. Real-device / host smoke verification, production secret provisioning, and the one-time mobile QR re-pair communication in Sections 5 and 6.
  6. Pre-existing non-auth repository gates: `ISSUE-001` / `ISSUE-014`, `ISSUE-004`, `ISSUE-019`, and `ISSUE-032`.

---

## 5. Required Manual iOS, Android, and Windows Verification

Execute the following manual verification pass on development/staging builds connected to a non-production staging API before production release:

### 5.1 iOS & Android Physical Device Matrix (`mobile-app/`)

1. **Initial QR Pairing & Provider Login:**
   - Scan a staging clinic QR code -> verify `POST /api/auth/pair` succeeds, SecureStore persists `refresh_token` + `registration_recovery_token`, and app routes to `LoginScreen`.
   - Sign in as Provider A -> verify `X-Provider-Session` is established and initial WatermelonDB/SQLCipher clinical pull + patient photo backfill succeed.
2. **Provider-Only Logout & Shared-Tablet Provider Switch:**
   - Sign out from Settings -> verify `POST /api/auth/logout` revokes only `X-Provider-Session` (`{}` body), app returns to `LoginScreen` **without** requiring QR re-pairing, and Provider B can immediately sign in on the same paired clinic.
3. **Biometric Sign-In & App Lock:**
   - Enable biometric app lock (Face ID / Touch ID on iOS; BiometricPrompt / device credential on Android), background the app past the lock timeout, verify `PrivacyShield` covers app-switcher preview, and verify cancelling biometric prompt falls back cleanly without wiping tokens.
4. **Multi-Clinic Pairing (`mode=add`), Switching & Unpairing:**
   - Pair a second staging clinic (`mode=add`) -> verify immediate provider login on Clinic 2 succeeds (no `403 DEVICE_SESSION_MISMATCH`).
   - Switch between Clinic 1 (with active provider session -> lands on `Schedule`) and a clinic after provider logout (no provider session -> lands on `LoginScreen` without `401` sync error).
   - Unpair Clinic 2 -> verify `POST /api/auth/unpair-clinic` revokes server pairing/sessions immediately and Clinic 1 remains active and unaffected.
5. **365-Day Registration Recovery & Kill-During-Logout Resilience:**
   - Force-expire the staging `DeviceSession` row in staging SQL (`expires_at < GETUTCDATE()`) while keeping `registration_recovery_credentials` valid -> reopen app and verify seamless `POST /api/auth/recover-registration` without QR re-scan, followed by provider login prompt.
   - Force-close the app mid-logout -> relaunch and verify `auth.logoutPending.v1` finishes local cleanup before rendering clinical routes.

### 5.2 Windows Server / Desktop Matrix (`sync-service/`)

1. **Fresh MSI Install & Upgrade Migration (On-Premise & Cloud):**
   - Install `Dentrooper360SyncService.msi` (signed in release pipeline) over a pre-Phase-4 installation -> verify legacy `clinic-core-refresh.bin` migrates to format version 2, `core-installation.json` is created, and `GET /api/auth/verify-customer?...&installationId=...` binds the `CoreSession`.
2. **Proactive Refresh & Clock-Skew Resilience:**
   - Advance host Windows clock +15 minutes relative to staging API -> verify `Date`-header-based scheduling still refreshes at 80% server lifetime without premature `ACCESS_TOKEN_EXPIRED` failures.
3. **Terminal Block Persistence & Manager Re-Authorization (Running & Stopped):**
   - Revoke the tenant's `CoreSession` in staging SQL -> verify next sync run records `SESSION_REVOKED`, writes `"state": "blocked"` to `clinic-core-refresh.bin`, and does **not** auto-reprovision across service restarts.
   - Open `Dentrooper360SyncService.Manager`, click **Save** on the tenant (both with service running and with service stopped) -> verify `clinic-core-refresh.bin` is cleared and the next sync run provisions a fresh bound `CoreSession`.
4. **Uninstall Hygiene:**
   - Uninstall via MSI/Wizard -> verify `service-config.json`, `runtime-sql-secret.bin`, `clinic-api-secret.bin`, `clinic-core-refresh.bin`, `core-installation.json`, `first-sync.state.json`, `photo-sync.state.json`, and `tenants\` are removed from `C:\ProgramData\Dentrooper360\SyncService`.

---

## 6. Deployment & Migration Checklist

1. **Pre-Cutover Secrets & Configuration (`backend-api`):**
   - Provision two cryptographically random, distinct 256-bit+ secrets for `Jwt__CoreSigningKey` and `Jwt__DeviceSigningKey` in the production secret store (never equal; no placeholder substrings; `ASPNETCORE_ENVIRONMENT=Production` enforces non-placeholder validation at startup).
   - Remove obsolete `Jwt__Secret` from deployment environment definitions if present.
   - Verify `Crm__BaseUrl`, `Crm__ApiKey` (`X_API_KEY`), `ConnectionStrings__DefaultConnection`, and explicit `AllowedHosts` are configured, and Core sync SQL package version `>= 6` (`TB_Operateur.Password`) is deployed.
2. **Database Backup & EF Core Migration:**
   - Take a full verified backup of the Clinic API SQL Server database (never touch Core clinic databases directly).
   - Apply EF Core migration `20261223202456_RefactorAuthenticationPhase1Sessions`:
     - Drops obsolete `provider_refresh_tokens`.
     - Creates `core_sessions`, `device_sessions`, `provider_sessions`, and `registration_recovery_credentials` with unique SHA-256 `token_hash` indexes and cascading FKs to `device_pairings`.
     - Re-scopes `session_refresh_tokens` to `core_sessions` / `device_sessions`.
     - Preserves all existing `device_pairings` rows (`Id`, `CustomerId`, `DeviceId`, `ProductId`) and `auth_audit_logs`.
3. **Backend API Rollout & Smoke Check:**
   - Deploy `Clinic.Api` and verify startup succeeds (`JwtOptionsValidator` + `CrmOptions` startup checks pass) and `GET /health` responds healthy.
4. **Windows Sync Service Rollout (`sync-service`):**
   - Deploy the upgraded `Dentrooper360SyncService` MSI/bundle to On-Premise and Cloud hosts.
   - Confirm each active tenant transitions its `clinic-core-refresh.bin` to format v2, writes `core-installation.json`, and completes a scheduled sync cycle without `SESSION_REVOKED` / `AUTHENTICATION_REQUIRED` blocks.
5. **Mobile Application Rollout & Clinic Communication (`mobile-app`):**
   - Release the updated iOS and Android builds (`EXPO_PUBLIC_API_URL` verified on public HTTPS origin).
   - Notify clinics that existing paired mobile devices perform a **one-time QR re-pair** after cutover (re-using their existing `(DeviceId, CustomerId)` slot without consuming extra device slots) to receive their persisted `DeviceSession` and 365-day `registration_recovery_token`; thereafter, routine provider sign-outs and 30-to-365-day inactivity recovery require **no** QR re-scanning.
6. **Post-Cutover Monitoring:**
   - Monitor `auth_audit_logs` for unexpected spikes in `RefreshReuseDetected`, `RecoveryReuseDetected`, `DeviceMismatch`, or `503 CUSTOMER_VALIDATION_UNAVAILABLE`, and verify `ISSUE-066` readiness (`core_sessions.installation_id` populated across all active Windows Sync Service hosts) before scheduling mandatory `installationId` enforcement in a future phase.

---

## 7. Final Acceptance Hardening (2026-12-27)

Targeted verification of the remaining acceptance findings on commit `05b76f3e`. This pass did not repeat the full repository audit and did not redesign CRM provisioning, QR pairing, offline grants, or clinical authorization.

| Finding | Result | Evidence |
| --- | --- | --- |
| Stale session writes | Confirmed defect, fixed. `handleStaleSessionWrite` previously returned a session that could mix the active clinic's access token with another clinic's refresh token, and `persistSession` revoked a still-registered clinic's rotated token after a generation change. Stale writes now archive into the captured clinic vault and reject the result. | `persistSession.ts`; `handleStaleSessionWrite.ts`; `recoverRegistration.ts`; `phase5SessionIsolation.test.ts`; `finalAcceptanceHardening.test.ts` |
| Offline provider logout | Confirmed defect, fixed (`ISSUE-065`). Logout now stores a revocation-only obligation, deletes the live provider session, and retries on the next launch. The pending token is not restored and is not attached to clinical requests. | `completeProviderLogout.ts`; `retryPendingProviderRevocations.ts`; `finalAcceptanceHardening.test.ts` |
| Tenant directory overlap | Confirmed defect, fixed (`ISSUE-069`). Manager upsert rejects overlapping directories. Worker skips a later overlapping index entry. | `TenantLayout.cs`; `TenantRegistryStore.cs`; `FileTenantRegistry.cs`; registry tests |
| Windows credential reset / tenant removal | Confirmed defect, fixed (`ISSUE-068`). Best-effort `POST /api/auth/logout` runs before local deletion. Failure does not block the local reset; the leftover server session then ends at the 90-day inactivity limit. | `TenantAuthSessionProvider.RemoveAsync`; `CoreSessionRevoker`; `ManagerWorkspace`; `TenantResourceTests`; `CoreSessionRevokerTests` |
| Provider session delivery | Confirmed contract inconsistency, fixed. Login returns `provider_session_token` in the body only. `X-Provider-Session` remains a request header. | `AuthController.Login`; `AuthApiContractTests.Login_ValidCredentials_ReturnsProviderProfileAndOpaqueProviderSession` |

Verification for this pass: backend Release build `0` warnings/`0` errors; safe backend tests `374` passed, `8` skipped, `1` pre-existing failure (`Payment_MissingRequiredCurrency_SkipsTheRow`); mobile `npm run check` exit `0` including `finalAcceptanceHardening.test.ts`; sync-service Release build succeeded with the pre-existing `System.Security.Cryptography.Pkcs` advisories; Worker `236`, Wizard `159`, Management `24`, and Sync `15` tests passed. SQL Server auth integration tests were not re-run because this pass did not change backend persistence. `npm run audit:ci` was not re-run; ISSUE-032 remains.

Remaining limitations after this hardening are the production-readiness items in Section 4.2, not unfinished authentication-acceptance defects from the six findings above.
