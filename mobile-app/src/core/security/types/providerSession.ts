/** Opaque provider session issued by login for one provider on one clinic registration. */
export type ProviderSession = {
  token: string;
  providerId: string;
  /** Internal operator UUID that owns this clinical session. */
  operatorId: string;
  customerId: string;
  /** Inactivity expiry reported by the server (ISO). The server extends it on use. */
  expiresAt: string | null;
  /** Absolute expiry (ISO). Never extended. */
  absoluteExpiresAt: string | null;
};
