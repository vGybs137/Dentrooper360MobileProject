/** `auth.providerSession.v1.<customerId>.<hex providerId>` holds one provider session record. */
export const PROVIDER_SESSION_PREFIX = "auth.providerSession.v1.";
/** `auth.providerSession.active.v1.<customerId>` names the provider whose session is restored for that clinic. */
export const ACTIVE_PROVIDER_SESSION_PREFIX = "auth.providerSession.active.v1.";
/** `auth.registrationRecovery.v1.<customerId>` holds the clinic registration recovery token. */
export const REGISTRATION_RECOVERY_PREFIX = "auth.registrationRecovery.v1.";
/**
 * Revocation-only provider tokens waiting for `POST /api/auth/logout`.
 * These records are never restored as a live provider session.
 */
export const PROVIDER_REVOCATION_PENDING_KEY = "auth.providerRevocationPending.v1";
