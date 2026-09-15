# Clinic.Application.Security

Greenfield security module. This is the **canonical** application-layer auth surface.
`Clinic.Application.Auth` remains as the legacy implementation used by bridging adapters
until later phases replace hashing, tokens, pairing, audit, and sync authorization.

## Boundaries

| Area          | Namespace                | Responsibility                                                    |
| ------------- | ------------------------ | ----------------------------------------------------------------- |
| Claims        | `Security`               | JWT claim type names                                              |
| Crypto        | `Security.Crypto`        | Argon2id; provider password = Argon2id(SHA-256 hex from core)     |
| Tokens        | `Security.Tokens`        | Access + refresh token issue/rotate/revoke                        |
| Sessions      | `Security.Sessions`      | Login, refresh, logout, me                                        |
| Pairing       | `Security.Pairing`       | QR registration key → rotated device API key; first vs add-clinic |
| Clinics       | `Security.Clinics`       | List memberships, switch clinic                                   |
| Audit         | `Security.Audit`         | Auth / clinic-switch audit events                                 |
| Authorization | `Security.Authorization` | JWT-only mobile sync; core API-key sync |

## Entrypoint

Call `AddApplicationSecurity(configuration)` from the API host.
Do **not** register `AddApplicationAuth` directly from `Program.cs`.

## Sync protocol

WatermelonDB pull/push payload shapes stay in `Clinic.Sync`.
This module only owns **who may call** sync and **what scope** they receive.
